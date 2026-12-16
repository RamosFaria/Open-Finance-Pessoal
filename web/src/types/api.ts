// Espelho exato dos DTOs retornados por OpenFinance.Api (FinanceModels.cs e SyncResult.cs).

export type AccountBalance = {
  id: string;
  itemId: string;
  connectorName: string | null;
  type: string | null;
  subtype: string | null;
  name: string | null;
  maskedNumber: string | null;
  currencyCode: string | null;
  balance: number | null;
  creditLimit: number | null;
  availableCreditLimit: number | null;
  balanceDueDate: string | null;
  updatedAt: string;
};

export type BalancesResponse = {
  asOf: string | null;
  accounts: AccountBalance[];
  bankBalanceTotal: number;
  creditOpenInvoiceTotal: number;
};

export type TransactionKind = "expense" | "income";

export type Transaction = {
  id: string;
  accountId: string;
  bookingDate: string | null;
  date: string;
  description: string;
  amount: number;
  currencyCode: string | null;
  kind: TransactionKind | null;
  category: string | null;
  pluggyCategory: string | null;
  status: string | null;
  excludedFromTotals: boolean;
  accountName?: string | null;
  accountType?: string | null;
};

export type TransactionPage = {
  total: number;
  limit: number;
  offset: number;
  items: Transaction[];
};

export type TransactionFilterParams = {
  from?: string;
  to?: string;
  category?: string;
  accountId?: string;
  kind?: TransactionKind;
  q?: string;
  limit?: number;
  offset?: number;
};

export type CategoryTotal = {
  category: string;
  total: number;
  count: number;
  sharePercent: number;
};

export type MonthlySummary = {
  month: string;
  from: string;
  to: string;
  income: number;
  expenses: number;
  net: number;
  excludedTotal: number;
  pendingCount: number;
  expensesByCategory: CategoryTotal[];
  incomeByCategory: CategoryTotal[];
};

export type MonthlyTrendPoint = {
  month: string;
  income: number;
  expenses: number;
  net: number;
};

export type MonthlyTrend = {
  months: MonthlyTrendPoint[];
};

export type CategoryInfo = {
  name: string;
  excludeFromTotals: boolean;
};

export type ItemStatus = {
  id: string;
  connectorName: string | null;
  status: string | null;
  consentExpiresAt: string | null;
  consentExpired: boolean;
  lastErrorCode: string | null;
  lastSyncedAt: string | null;
};

export type SyncStatus = {
  lastSyncedAt: string | null;
  anyConsentExpired: boolean;
  items: ItemStatus[];
};

export type ItemSyncResult = {
  itemId: string;
  connectorName: string | null;
  status: string | null;
  consentExpiresAt: string | null;
  consentExpired: boolean;
  emptyRead: boolean;
  consentWarning: string | null;
  accountsSynced: number;
  transactionsAdded: number;
  transactionsUpdated: number;
  errorCode: string | null;
};

export type SyncResult = {
  syncedAt: string;
  hasExpiredConsent: boolean;
  items: ItemSyncResult[];
};
