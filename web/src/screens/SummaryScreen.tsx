import { useEffect, useState } from "react";
import { api } from "../api/client";
import { CategoryChart } from "../components/CategoryChart";
import { MonthlyTrendChart } from "../components/MonthlyTrendChart";
import type {
  BalancesResponse,
  MonthlySummary,
  MonthlyTrend,
  Transaction,
  TransactionKind,
} from "../types/api";
import {
  formatDateOnly,
  formatDateTime,
  formatMoney,
  formatMonthLabel,
  getCurrentMonth,
  shiftMonth,
} from "../utils/format";

type Props = {
  refreshToken: number;
  onInspectCategory: (from: string, to: string, category: string, kind: TransactionKind) => void;
};

function formatDelta(current: number, previous: number | undefined): string | null {
  if (previous === undefined || previous <= 0) return null;
  const pct = ((current - previous) / previous) * 100;
  const sign = pct > 0 ? "+" : "";
  return `${sign}${pct.toFixed(1)}% vs mês anterior`;
}

export function SummaryScreen({ refreshToken, onInspectCategory }: Props) {
  const [month, setMonth] = useState<string>(() => getCurrentMonth());
  const [balances, setBalances] = useState<BalancesResponse | null>(null);
  const [summary, setSummary] = useState<MonthlySummary | null>(null);
  const [trend, setTrend] = useState<MonthlyTrend | null>(null);
  const [topExpenses, setTopExpenses] = useState<Transaction[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    Promise.all([
      api.getBalances(),
      api.getMonthlySummary(month),
      api.getMonthlyTrend(month, 6),
    ])
      .then(async ([balancesData, summaryData, trendData]) => {
        if (cancelled) return;
        setBalances(balancesData);
        setSummary(summaryData);
        setTrend(trendData);

        // Carrega as maiores despesas do mês selecionado (excluindo transferências).
        const txPage = await api.getTransactions({
          from: summaryData.from,
          to: summaryData.to,
          kind: "expense",
          limit: 200,
          offset: 0,
        });
        if (cancelled) return;
        const largest = txPage.items
          .filter((t) => !t.excludedFromTotals)
          .sort((a, b) => Math.abs(b.amount) - Math.abs(a.amount))
          .slice(0, 5);
        setTopExpenses(largest);
      })
      .catch((err: unknown) => {
        if (cancelled) return;
        setError(err instanceof Error ? err.message : "Erro ao carregar resumo.");
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [month, refreshToken]);

  const prevPoint =
    trend && trend.months.length >= 2 ? trend.months[trend.months.length - 2] : undefined;
  const incomeDelta = summary ? formatDelta(summary.income, prevPoint?.income) : null;
  const expenseDelta = summary ? formatDelta(summary.expenses, prevPoint?.expenses) : null;
  const savingsRate =
    summary && summary.income > 0 ? ((summary.net / summary.income) * 100).toFixed(1) : null;

  return (
    <div className="stack">
      <div className="month-bar">
        <button
          type="button"
          className="btn-secondary"
          onClick={() => setMonth((m) => shiftMonth(m, -1))}
        >
          ← Mês anterior
        </button>
        <div className="month-title">
          <strong>{formatMonthLabel(month)}</strong>
          <span className="muted">{month}</span>
        </div>
        <button
          type="button"
          className="btn-secondary"
          onClick={() => setMonth((m) => shiftMonth(m, 1))}
        >
          Próximo mês →
        </button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {loading && <p className="muted">Carregando...</p>}

      {!loading && balances && summary && (
        <>
          <section className="kpi-grid">
            <div className="card">
              <span className="kpi-label">Receitas do mês</span>
              <strong className="kpi-value text-income">
                {formatMoney(summary.income)}
              </strong>
              <span className="kpi-sub">{incomeDelta ?? "Entradas no período"}</span>
            </div>

            <div className="card">
              <span className="kpi-label">Despesas do mês</span>
              <strong className="kpi-value text-expense">
                {formatMoney(summary.expenses)}
              </strong>
              <span className="kpi-sub">{expenseDelta ?? "Saídas no período"}</span>
            </div>

            <div className="card">
              <span className="kpi-label">Balanço do mês</span>
              <strong
                className={`kpi-value ${summary.net >= 0 ? "text-income" : "text-expense"}`}
              >
                {summary.net >= 0 ? "+" : ""}
                {formatMoney(summary.net)}
              </strong>
              <span className="kpi-sub">
                {savingsRate !== null
                  ? `Taxa de economia: ${savingsRate}%`
                  : "Receitas menos despesas"}
              </span>
            </div>

            <div className="card">
              <span className="kpi-label">Saldo em contas</span>
              <strong className="kpi-value">{formatMoney(balances.bankBalanceTotal)}</strong>
              <span className="kpi-sub">
                Atualizado em {formatDateTime(balances.asOf)}
              </span>
            </div>
          </section>

          {trend && (
            <section className="card">
              <div className="section-header">
                <h2>Evolução mensal (últimos 6 meses)</h2>
                <span className="muted">Receitas vs Despesas</span>
              </div>
              <MonthlyTrendChart
                points={trend.months}
                selectedMonth={month}
                onSelectMonth={setMonth}
              />
            </section>
          )}

          <div className="two-col">
            <section className="card">
              <div className="section-header">
                <h2>Gastos por categoria</h2>
                <span className="muted small">Clique para filtrar transações</span>
              </div>
              <CategoryChart
                items={summary.expensesByCategory}
                onSelectCategory={(cat) =>
                  onInspectCategory(summary.from, summary.to, cat, "expense")
                }
              />
              {(summary.excludedTotal > 0 || summary.pendingCount > 0) && (
                <p className="footnote">
                  {summary.excludedTotal > 0 && (
                    <>
                      Transferências, investimentos e pagamentos de fatura fora dos totais:{" "}
                      <strong>{formatMoney(summary.excludedTotal)}</strong>.{" "}
                    </>
                  )}
                  {summary.pendingCount > 0 && (
                    <>Pendentes no mês: {summary.pendingCount}.</>
                  )}
                </p>
              )}
            </section>

            <section className="card">
              <div className="section-header">
                <h2>Maiores despesas do mês</h2>
                <span className="muted small">Top 5</span>
              </div>
              {topExpenses.length === 0 ? (
                <p className="muted">Sem despesas registradas neste mês.</p>
              ) : (
                <div className="tx-list">
                  {topExpenses.map((tx) => (
                    <div className="tx-item" key={tx.id}>
                      <div className="tx-main">
                        <div className="tx-desc">{tx.description}</div>
                        <div className="tx-meta">
                          <span>{formatDateOnly(tx.bookingDate)}</span>
                          {tx.category && <span className="badge">{tx.category}</span>}
                        </div>
                      </div>
                      <div className="tx-amount text-expense">
                        - {formatMoney(Math.abs(tx.amount), tx.currencyCode)}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </section>
          </div>

          {summary.incomeByCategory.length > 0 && (
            <section className="card">
              <div className="section-header">
                <h2>Receitas por categoria</h2>
                <span className="muted small">Clique para filtrar transações</span>
              </div>
              <CategoryChart
                items={summary.incomeByCategory}
                emptyMessage="Sem receitas neste mês."
                onSelectCategory={(cat) =>
                  onInspectCategory(summary.from, summary.to, cat, "income")
                }
              />
            </section>
          )}

          <section className="card">
            <div className="section-header">
              <h2>Contas</h2>
              <span className="muted">{balances.accounts.length} conta(s)</span>
            </div>
            {balances.accounts.length === 0 ? (
              <p className="muted">
                Nenhuma conta sincronizada ainda. Vá em Configurações e clique em Sincronizar.
              </p>
            ) : (
              <div className="account-list">
                {balances.accounts.map((acc) => {
                  const isCredit = acc.type?.toUpperCase() === "CREDIT";
                  return (
                    <div className="account-item" key={acc.id}>
                      <div>
                        <div className="account-name">
                          {acc.name || acc.subtype || "Conta"}{" "}
                          {acc.maskedNumber && (
                            <span className="muted">{acc.maskedNumber}</span>
                          )}
                        </div>
                        <div className="muted small">
                          {acc.connectorName || "Instituição"} ·{" "}
                          {isCredit ? "Cartão de crédito" : "Conta bancária"}
                          {isCredit && acc.balanceDueDate && (
                            <> · Vence em {formatDateOnly(acc.balanceDueDate)}</>
                          )}
                        </div>
                      </div>
                      <div className="account-balance">
                        <strong>{formatMoney(acc.balance, acc.currencyCode)}</strong>
                        {isCredit && acc.availableCreditLimit !== null && (
                          <span className="muted small">
                            Limite disp.: {formatMoney(acc.availableCreditLimit, acc.currencyCode)}
                          </span>
                        )}
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </section>
        </>
      )}
    </div>
  );
}
