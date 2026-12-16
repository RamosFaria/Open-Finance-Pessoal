import { useState } from "react";
import { SettingsScreen } from "./screens/SettingsScreen";
import { SummaryScreen } from "./screens/SummaryScreen";
import {
  TransactionsScreen,
  type InitialTransactionFilter,
} from "./screens/TransactionsScreen";
import type { TransactionKind } from "./types/api";

type Tab = "summary" | "transactions" | "settings";

export default function App() {
  const [tab, setTab] = useState<Tab>("summary");
  const [refreshToken, setRefreshToken] = useState(0);
  const [pendingFilter, setPendingFilter] = useState<InitialTransactionFilter | null>(null);

  function handleInspectCategory(
    from: string,
    to: string,
    category: string,
    kind: TransactionKind,
  ) {
    setPendingFilter({ from, to, category, kind });
    setTab("transactions");
  }

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="topbar-inner">
          <div className="brand">
            <h1>Open Finance</h1>
            <span className="brand-tag">Local · Somente leitura</span>
          </div>
          <nav className="tabs" aria-label="Navegação principal">
            <button
              type="button"
              className={tab === "summary" ? "tab tab-active" : "tab"}
              onClick={() => setTab("summary")}
            >
              Resumo
            </button>
            <button
              type="button"
              className={tab === "transactions" ? "tab tab-active" : "tab"}
              onClick={() => setTab("transactions")}
            >
              Transações
            </button>
            <button
              type="button"
              className={tab === "settings" ? "tab tab-active" : "tab"}
              onClick={() => setTab("settings")}
            >
              Configurações
            </button>
          </nav>
        </div>
      </header>

      <main className="content">
        {tab === "summary" && (
          <SummaryScreen
            refreshToken={refreshToken}
            onInspectCategory={handleInspectCategory}
          />
        )}
        {tab === "transactions" && (
          <TransactionsScreen
            refreshToken={refreshToken}
            initialFilter={pendingFilter}
            onConsumeInitialFilter={() => setPendingFilter(null)}
          />
        )}
        {tab === "settings" && (
          <SettingsScreen onSynced={() => setRefreshToken((n) => n + 1)} />
        )}
      </main>
    </div>
  );
}
