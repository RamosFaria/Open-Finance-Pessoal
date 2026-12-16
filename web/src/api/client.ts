import type {
  BalancesResponse,
  CategoryInfo,
  MonthlySummary,
  MonthlyTrend,
  SyncResult,
  SyncStatus,
  TransactionFilterParams,
  TransactionPage,
} from "../types/api";

// API roda apenas localmente em 127.0.0.1:5106.
const API_BASE = (import.meta.env.VITE_API_URL as string | undefined)?.replace(/\/+$/, "") || "http://127.0.0.1:5106";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_BASE}${path}`, {
      ...init,
      headers: {
        Accept: "application/json",
        ...init?.headers,
      },
    });
  } catch {
    throw new Error("Não foi possível conectar à API local (http://127.0.0.1:5106). Verifique se o backend está rodando.");
  }

  if (!response.ok) {
    let message = `Erro HTTP ${response.status}`;
    try {
      const body = (await response.json()) as { message?: string };
      if (body.message) {
        message = body.message;
      }
    } catch {
      // Ignora corpo não-JSON.
    }
    throw new Error(message);
  }

  return (await response.json()) as T;
}

export const api = {
  getBalances: () => request<BalancesResponse>("/api/accounts"),

  getMonthlySummary: (month: string) =>
    request<MonthlySummary>(`/api/summary/monthly?month=${encodeURIComponent(month)}`),

  getMonthlyTrend: (month: string, months = 6) =>
    request<MonthlyTrend>(
      `/api/summary/trend?month=${encodeURIComponent(month)}&months=${months}`,
    ),

  getCategories: () => request<CategoryInfo[]>("/api/categories"),

  getTransactions: (params: TransactionFilterParams) => {
    const query = new URLSearchParams();
    if (params.from) query.set("from", params.from);
    if (params.to) query.set("to", params.to);
    if (params.category) query.set("category", params.category);
    if (params.accountId) query.set("accountId", params.accountId);
    if (params.kind) query.set("kind", params.kind);
    if (params.q) query.set("q", params.q);
    if (params.limit !== undefined) query.set("limit", String(params.limit));
    if (params.offset !== undefined) query.set("offset", String(params.offset));
    const qs = query.toString();
    return request<TransactionPage>(`/api/transactions${qs ? `?${qs}` : ""}`);
  },

  getSyncStatus: () => request<SyncStatus>("/api/sync/status"),

  triggerSync: () => request<SyncResult>("/api/sync", { method: "POST" }),
};
