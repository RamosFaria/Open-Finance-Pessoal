import { useEffect, useState } from "react";
import { api } from "../api/client";
import type {
  AccountBalance,
  CategoryInfo,
  Transaction,
  TransactionKind,
  TransactionPage,
} from "../types/api";
import { formatDateOnly, formatMoney } from "../utils/format";

const PAGE_SIZE = 50;

export type InitialTransactionFilter = {
  from?: string;
  to?: string;
  category?: string;
  kind?: TransactionKind;
};

type Props = {
  refreshToken: number;
  initialFilter?: InitialTransactionFilter | null;
  onConsumeInitialFilter?: () => void;
};

function toIsoDate(date: Date): string {
  const y = date.getFullYear();
  const m = String(date.getMonth() + 1).padStart(2, "0");
  const d = String(date.getDate()).padStart(2, "0");
  return `${y}-${m}-${d}`;
}

function exportCsv(items: Transaction[]) {
  const header = ["Data", "Descrição", "Categoria", "Conta", "Tipo", "Valor", "ForaDosTotais"];
  const escape = (v: string) => `"${v.replace(/"/g, '""')}"`;
  const rows = items.map((t) => [
    t.bookingDate ?? "",
    t.description,
    t.category ?? "",
    t.accountName ?? "",
    t.kind ?? "",
    String(t.kind === "expense" ? -Math.abs(t.amount) : Math.abs(t.amount)),
    t.excludedFromTotals ? "sim" : "nao",
  ]);
  const csv = [header, ...rows].map((r) => r.map(escape).join(";")).join("\r\n");
  const blob = new Blob(["\uFEFF" + csv], { type: "text/csv;charset=utf-8;" });
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = `transacoes-${toIsoDate(new Date())}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}

export function TransactionsScreen({
  refreshToken,
  initialFilter,
  onConsumeInitialFilter,
}: Props) {
  const [from, setFrom] = useState(initialFilter?.from ?? "");
  const [to, setTo] = useState(initialFilter?.to ?? "");
  const [category, setCategory] = useState(initialFilter?.category ?? "");
  const [accountId, setAccountId] = useState("");
  const [kind, setKind] = useState<"" | TransactionKind>(initialFilter?.kind ?? "");
  const [search, setSearch] = useState("");
  const [offset, setOffset] = useState(0);

  const [categories, setCategories] = useState<CategoryInfo[]>([]);
  const [accounts, setAccounts] = useState<AccountBalance[]>([]);
  const [page, setPage] = useState<TransactionPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!initialFilter) return;
    setFrom(initialFilter.from ?? "");
    setTo(initialFilter.to ?? "");
    setCategory(initialFilter.category ?? "");
    setKind(initialFilter.kind ?? "");
    setOffset(0);
    onConsumeInitialFilter?.();
  }, [initialFilter, onConsumeInitialFilter]);

  useEffect(() => {
    let cancelled = false;
    Promise.all([api.getCategories(), api.getBalances()])
      .then(([catList, bal]) => {
        if (cancelled) return;
        setCategories(catList);
        setAccounts(bal.accounts);
      })
      .catch(() => {
        // O erro principal já aparece no carregamento das transações.
      });
    return () => {
      cancelled = true;
    };
  }, [refreshToken]);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    api
      .getTransactions({
        from: from || undefined,
        to: to || undefined,
        category: category || undefined,
        accountId: accountId || undefined,
        kind: kind || undefined,
        q: search.trim() || undefined,
        limit: PAGE_SIZE,
        offset,
      })
      .then((data) => {
        if (!cancelled) setPage(data);
      })
      .catch((err: unknown) => {
        if (!cancelled) {
          setError(err instanceof Error ? err.message : "Erro ao carregar transações.");
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [from, to, category, accountId, kind, search, offset, refreshToken]);

  function resetFilters() {
    setFrom("");
    setTo("");
    setCategory("");
    setAccountId("");
    setKind("");
    setSearch("");
    setOffset(0);
  }

  function applyQuickPeriod(preset: "this-month" | "last-month" | "last-30" | "all") {
    const now = new Date();
    if (preset === "all") {
      setFrom("");
      setTo("");
    } else if (preset === "this-month") {
      const start = new Date(now.getFullYear(), now.getMonth(), 1);
      const end = new Date(now.getFullYear(), now.getMonth() + 1, 0);
      setFrom(toIsoDate(start));
      setTo(toIsoDate(end));
    } else if (preset === "last-month") {
      const start = new Date(now.getFullYear(), now.getMonth() - 1, 1);
      const end = new Date(now.getFullYear(), now.getMonth(), 0);
      setFrom(toIsoDate(start));
      setTo(toIsoDate(end));
    } else {
      const start = new Date(now);
      start.setDate(now.getDate() - 30);
      setFrom(toIsoDate(start));
      setTo(toIsoDate(now));
    }
    setOffset(0);
  }

  const hasFilters = Boolean(from || to || category || accountId || kind || search.trim());
  const total = page?.total ?? 0;
  const showingFrom = total === 0 ? 0 : offset + 1;
  const showingTo = Math.min(offset + PAGE_SIZE, total);

  const pageIncome = (page?.items ?? [])
    .filter((t) => !t.excludedFromTotals && t.kind === "income")
    .reduce((acc, t) => acc + Math.abs(t.amount), 0);
  const pageExpenses = (page?.items ?? [])
    .filter((t) => !t.excludedFromTotals && t.kind === "expense")
    .reduce((acc, t) => acc + Math.abs(t.amount), 0);

  return (
    <div className="stack">
      <section className="card">
        <div className="section-header">
          <h2>Filtros</h2>
          <div className="chip-row">
            <button type="button" className="chip" onClick={() => applyQuickPeriod("this-month")}>
              Este mês
            </button>
            <button type="button" className="chip" onClick={() => applyQuickPeriod("last-month")}>
              Mês passado
            </button>
            <button type="button" className="chip" onClick={() => applyQuickPeriod("last-30")}>
              Últimos 30 dias
            </button>
            <button type="button" className="chip" onClick={() => applyQuickPeriod("all")}>
              Tudo
            </button>
            {hasFilters && (
              <button type="button" className="btn-link" onClick={resetFilters}>
                Limpar
              </button>
            )}
          </div>
        </div>

        <div className="filters-grid">
          <label className="field">
            <span>De</span>
            <input
              type="date"
              value={from}
              onChange={(e) => {
                setFrom(e.target.value);
                setOffset(0);
              }}
            />
          </label>

          <label className="field">
            <span>Até</span>
            <input
              type="date"
              value={to}
              onChange={(e) => {
                setTo(e.target.value);
                setOffset(0);
              }}
            />
          </label>

          <label className="field">
            <span>Categoria</span>
            <select
              value={category}
              onChange={(e) => {
                setCategory(e.target.value);
                setOffset(0);
              }}
            >
              <option value="">Todas</option>
              {categories.map((c) => (
                <option key={c.name} value={c.name}>
                  {c.name}
                </option>
              ))}
              <option value="Outros">Outros</option>
            </select>
          </label>

          <label className="field">
            <span>Conta</span>
            <select
              value={accountId}
              onChange={(e) => {
                setAccountId(e.target.value);
                setOffset(0);
              }}
            >
              <option value="">Todas</option>
              {accounts.map((a) => (
                <option key={a.id} value={a.id}>
                  {a.name || a.subtype || a.id}
                </option>
              ))}
            </select>
          </label>

          <label className="field">
            <span>Tipo</span>
            <select
              value={kind}
              onChange={(e) => {
                setKind(e.target.value as "" | TransactionKind);
                setOffset(0);
              }}
            >
              <option value="">Todos</option>
              <option value="expense">Despesas</option>
              <option value="income">Receitas</option>
            </select>
          </label>

          <label className="field field-wide">
            <span>Descrição</span>
            <input
              type="search"
              placeholder="Buscar por estabelecimento ou texto..."
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setOffset(0);
              }}
            />
          </label>
        </div>
      </section>

      {error && <div className="alert alert-error">{error}</div>}

      <section className="card">
        <div className="section-header">
          <div>
            <h2>Transações</h2>
            <span className="muted small">
              {total > 0 ? `Mostrando ${showingFrom}–${showingTo} de ${total}` : "0 resultados"}
              {page && page.items.length > 0 && (
                <>
                  {" "}
                  · Entradas:{" "}
                  <strong className="text-income">{formatMoney(pageIncome)}</strong> · Saídas:{" "}
                  <strong className="text-expense">{formatMoney(pageExpenses)}</strong>
                </>
              )}
            </span>
          </div>
          {page && page.items.length > 0 && (
            <button
              type="button"
              className="btn-secondary"
              onClick={() => exportCsv(page.items)}
            >
              Exportar CSV
            </button>
          )}
        </div>

        {loading && <p className="muted">Carregando...</p>}

        {!loading && page && page.items.length === 0 && (
          <p className="muted">Nenhuma transação encontrada para os filtros atuais.</p>
        )}

        {!loading && page && page.items.length > 0 && (
          <>
            <div className="tx-list">
              {page.items.map((tx) => {
                const isExpense = tx.kind === "expense";
                const absAmount = Math.abs(tx.amount);
                return (
                  <div className="tx-item" key={tx.id}>
                    <div className="tx-main">
                      <div className="tx-desc">{tx.description}</div>
                      <div className="tx-meta">
                        <span>{formatDateOnly(tx.bookingDate)}</span>
                        {tx.accountName && <span>· {tx.accountName}</span>}
                        {tx.category && <span className="badge">{tx.category}</span>}
                        {tx.excludedFromTotals && (
                          <span className="badge badge-muted">Fora dos totais</span>
                        )}
                        {tx.status?.toUpperCase() === "PENDING" && (
                          <span className="badge badge-warn">Pendente</span>
                        )}
                      </div>
                    </div>
                    <div
                      className={`tx-amount ${
                        tx.excludedFromTotals
                          ? "muted"
                          : isExpense
                            ? "text-expense"
                            : "text-income"
                      }`}
                    >
                      {isExpense ? "-" : "+"} {formatMoney(absAmount, tx.currencyCode)}
                    </div>
                  </div>
                );
              })}
            </div>

            <div className="pagination">
              <button
                type="button"
                className="btn-secondary"
                disabled={offset === 0}
                onClick={() => setOffset((o) => Math.max(0, o - PAGE_SIZE))}
              >
                ← Anterior
              </button>
              <button
                type="button"
                className="btn-secondary"
                disabled={offset + PAGE_SIZE >= total}
                onClick={() => setOffset((o) => o + PAGE_SIZE)}
              >
                Próxima →
              </button>
            </div>
          </>
        )}
      </section>
    </div>
  );
}
