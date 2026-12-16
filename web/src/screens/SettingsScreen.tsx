import { useEffect, useState } from "react";
import { api } from "../api/client";
import type { SyncResult, SyncStatus } from "../types/api";
import { formatDateTime } from "../utils/format";

type Props = {
  onSynced: () => void;
};

export function SettingsScreen({ onSynced }: Props) {
  const [status, setStatus] = useState<SyncStatus | null>(null);
  const [lastResult, setLastResult] = useState<SyncResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [syncing, setSyncing] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function loadStatus() {
    setLoading(true);
    setError(null);
    try {
      const data = await api.getSyncStatus();
      setStatus(data);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "Erro ao consultar status.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadStatus();
  }, []);

  async function handleSync() {
    setSyncing(true);
    setError(null);
    try {
      const result = await api.triggerSync();
      setLastResult(result);
      const updated = await api.getSyncStatus();
      setStatus(updated);
      onSynced();
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : "Falha ao sincronizar.");
    } finally {
      setSyncing(false);
    }
  }

  return (
    <div className="stack">
      <section className="card">
        <div className="section-header">
          <div>
            <h2>Sincronização com a Pluggy</h2>
            <p className="muted small">
              Última sincronização:{" "}
              <strong>{formatDateTime(status?.lastSyncedAt)}</strong>
            </p>
          </div>
          <button
            type="button"
            className="btn-primary"
            disabled={syncing}
            onClick={handleSync}
          >
            {syncing ? "Sincronizando..." : "Sincronizar agora"}
          </button>
        </div>

        {error && <div className="alert alert-error">{error}</div>}

        {status?.anyConsentExpired && (
          <div className="alert alert-warn">
            Pelo menos uma conexão está com consentimento expirado. Renove o
            consentimento no Meu Pluggy e sincronize novamente.
          </div>
        )}

        {lastResult && (
          <div className="alert alert-ok">
            <strong>Sincronização concluída em {formatDateTime(lastResult.syncedAt)}</strong>
            <ul className="result-list">
              {lastResult.items.map((item) => (
                <li key={item.itemId}>
                  {item.connectorName || item.itemId}: {item.accountsSynced} conta(s),{" "}
                  {item.transactionsAdded} nova(s), {item.transactionsUpdated} atualizada(s)
                  {item.errorCode ? ` · Erro: ${item.errorCode}` : ""}
                  {item.consentWarning ? ` · ${item.consentWarning}` : ""}
                </li>
              ))}
            </ul>
          </div>
        )}
      </section>

      <section className="card">
        <div className="section-header">
          <h2>Conexões configuradas</h2>
          <span className="muted">{status?.items.length ?? 0} item(ns)</span>
        </div>

        {loading && <p className="muted">Carregando...</p>}

        {!loading && status && status.items.length === 0 && (
          <p className="muted">
            Nenhum item registrado ainda. Clique em "Sincronizar agora".
          </p>
        )}

        {!loading && status && status.items.length > 0 && (
          <div className="account-list">
            {status.items.map((item) => (
              <div className="account-item" key={item.id}>
                <div>
                  <div className="account-name">
                    {item.connectorName || "Conexão Pluggy"}{" "}
                    {item.consentExpired && (
                      <span className="badge badge-warn">Consentimento expirado</span>
                    )}
                  </div>
                  <div className="muted small">
                    Status: {item.status || "—"} · Sincronizado:{" "}
                    {formatDateTime(item.lastSyncedAt)}
                  </div>
                  {item.consentExpiresAt && (
                    <div className="muted small">
                      Consentimento válido até: {formatDateTime(item.consentExpiresAt)}
                    </div>
                  )}
                  {item.lastErrorCode && (
                    <div className="text-expense small">
                      Último erro: {item.lastErrorCode}
                    </div>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
