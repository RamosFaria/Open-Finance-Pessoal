namespace OpenFinance.Api.Providers;

// Provedor determinístico de demonstração (modo portfólio/offline).
// Gera contas, saldos e 3 meses de transações realistas com seed fixa, sem chamar a internet.
public sealed class FakeProvider(TimeProvider timeProvider, int seed = 2026) : IBankDataProvider
{
    private const string BankItemId = "demo-item-banco";
    private const string CardItemId = "demo-item-cartao";

    private const string CheckingAccountId = "demo-acc-corrente";
    private const string SavingsAccountId = "demo-acc-reserva";
    private const string CreditAccountId = "demo-acc-cartao";

    public string Name => "Fake";

    public IReadOnlyList<string> GetConfiguredItemIds() => [BankItemId, CardItemId];

    public Task<BankItem> GetItemAsync(string itemId, CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMonths(10);

        BankItem item = itemId switch
        {
            BankItemId => new BankItem(
                Id: BankItemId,
                ConnectorName: "Banco Demo (Conta)",
                Status: "UPDATED",
                ExecutionStatus: "SUCCESS",
                ConsentExpiresAt: expiresAt,
                ErrorCode: null),
            CardItemId => new BankItem(
                Id: CardItemId,
                ConnectorName: "Cartão Demo",
                Status: "UPDATED",
                ExecutionStatus: "SUCCESS",
                ConsentExpiresAt: expiresAt,
                ErrorCode: null),
            _ => throw new KeyNotFoundException($"Item demo desconhecido: {itemId}"),
        };

        return Task.FromResult(item);
    }

    public Task<List<BankAccount>> GetAccountsAsync(string itemId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var nextDueDate = new DateOnly(today.Year, today.Month, Math.Min(15, DateTime.DaysInMonth(today.Year, today.Month)));
        if (nextDueDate < today)
        {
            var nextMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
            nextDueDate = new DateOnly(nextMonth.Year, nextMonth.Month, 15);
        }

        List<BankAccount> accounts = itemId switch
        {
            BankItemId =>
            [
                new BankAccount(
                    Id: CheckingAccountId,
                    Type: "BANK",
                    Subtype: "CHECKING_ACCOUNT",
                    Name: "Conta Corrente Demo",
                    MarketingName: "Conta Digital",
                    Number: "0001/98421-0",
                    CurrencyCode: "BRL",
                    Balance: 4820.55m,
                    CreditLimit: null,
                    AvailableCreditLimit: null,
                    BalanceDueDate: null),
                new BankAccount(
                    Id: SavingsAccountId,
                    Type: "BANK",
                    Subtype: "SAVINGS_ACCOUNT",
                    Name: "Reserva de Emergência",
                    MarketingName: "Poupança Demo",
                    Number: "0001/98421-5",
                    CurrencyCode: "BRL",
                    Balance: 12450.00m,
                    CreditLimit: null,
                    AvailableCreditLimit: null,
                    BalanceDueDate: null),
            ],
            CardItemId =>
            [
                new BankAccount(
                    Id: CreditAccountId,
                    Type: "CREDIT",
                    Subtype: "CREDIT_CARD",
                    Name: "Cartão Demo Platinum",
                    MarketingName: "Platinum",
                    Number: "5412 0000 0000 4321",
                    CurrencyCode: "BRL",
                    Balance: 1642.80m,
                    CreditLimit: 8000.00m,
                    AvailableCreditLimit: 6357.20m,
                    BalanceDueDate: nextDueDate),
            ],
            _ => [],
        };

        return Task.FromResult(accounts);
    }

    public Task<List<BankTransaction>> GetTransactionsAsync(string accountId, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var currentMonthStart = new DateOnly(today.Year, today.Month, 1);

        var result = accountId switch
        {
            CheckingAccountId => GenerateCheckingTransactions(currentMonthStart, today),
            SavingsAccountId => GenerateSavingsTransactions(currentMonthStart, today),
            CreditAccountId => GenerateCreditTransactions(currentMonthStart, today),
            _ => [],
        };

        return Task.FromResult(result);
    }

    private List<BankTransaction> GenerateCheckingTransactions(DateOnly currentMonthStart, DateOnly today)
    {
        var list = new List<BankTransaction>();

        for (var offset = 0; offset < 3; offset++)
        {
            var month = currentMonthStart.AddMonths(-offset);
            var rng = CreateMonthRandom(month, salt: 1);

            AddIfNotFuture(list, today, CheckingAccountId, month, 5, "Salário Mensal", 6800.00m, "CREDIT", "Income", "sal");
            AddIfNotFuture(list, today, CheckingAccountId, month, 7, "Aluguel Apartamento", -1950.00m, "DEBIT", null, "alu");
            AddIfNotFuture(list, today, CheckingAccountId, month, 8, "Condomínio Edifício", -480.00m, "DEBIT", null, "cnd");
            AddIfNotFuture(list, today, CheckingAccountId, month, 10, "Energia Elétrica", -RoundMoney(145m + rng.Next(0, 65)), "DEBIT", null, "ene");
            AddIfNotFuture(list, today, CheckingAccountId, month, 12, "Internet Fibra", -119.90m, "DEBIT", null, "net");
            AddIfNotFuture(list, today, CheckingAccountId, month, 15, "Pagamento de Fatura Cartão", -RoundMoney(1350m + rng.Next(0, 420)), "DEBIT", null, "fat");
            AddIfNotFuture(list, today, CheckingAccountId, month, 18, "PIX mesma titularidade", -600.00m, "DEBIT", null, "pix");
            AddIfNotFuture(list, today, CheckingAccountId, month, 20, "Transporte público", -120.00m, "DEBIT", null, "spt");
            AddIfNotFuture(list, today, CheckingAccountId, month, 22, "Padaria Central", -RoundMoney(24m + rng.Next(0, 28)), "DEBIT", null, "pad");
        }

        return list;
    }

    private List<BankTransaction> GenerateSavingsTransactions(DateOnly currentMonthStart, DateOnly today)
    {
        var list = new List<BankTransaction>();

        for (var offset = 0; offset < 3; offset++)
        {
            var month = currentMonthStart.AddMonths(-offset);
            AddIfNotFuture(list, today, SavingsAccountId, month, 18, "PIX mesma titularidade", 600.00m, "CREDIT", null, "dep");
            AddIfNotFuture(list, today, SavingsAccountId, month, 28, "Rendimento Poupança", 74.20m, "CREDIT", "Investments", "ren");
        }

        return list;
    }

    private List<BankTransaction> GenerateCreditTransactions(DateOnly currentMonthStart, DateOnly today)
    {
        var list = new List<BankTransaction>();

        // No padrão Pluggy, compras no cartão de crédito vêm com valor POSITIVO.
        var variablePurchases = new (string Desc, int Min, int Max, string Tag)[]
        {
            ("Supermercado Central", 180, 390, "sup1"),
            ("Delivery *Restaurante", 45, 110, "ifo1"),
            ("Aplicativo de transporte", 18, 46, "ube1"),
            ("Farmácia Central", 35, 130, "far1"),
            ("Loja Online *Compra", 75, 290, "mli1"),
            ("Restaurante Sabor Caseiro", 42, 95, "res1"),
            ("Posto Combustível", 140, 230, "pos1"),
            ("Cafeteria Central", 16, 38, "caf1"),
            ("Marketplace *Pedido", 60, 240, "ama1"),
            ("Delivery *Mercado", 65, 160, "ifo2"),
            ("Aplicativo de transporte", 22, 52, "ube2"),
            ("Papelaria Central", 28, 85, "pap1"),
        };

        for (var offset = 0; offset < 3; offset++)
        {
            var month = currentMonthStart.AddMonths(-offset);
            var rng = CreateMonthRandom(month, salt: 2);
            var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);

            // Assinaturas fixas
            AddIfNotFuture(list, today, CreditAccountId, month, 3, "Assinatura Streaming", 44.90m, "DEBIT", null, "nflx");
            AddIfNotFuture(list, today, CreditAccountId, month, 6, "Assinatura Música", 21.90m, "DEBIT", null, "spot");
            AddIfNotFuture(list, today, CreditAccountId, month, 9, "Assinatura Nuvem", 14.90m, "DEBIT", null, "icld");

            // Compras variáveis determinísticas ao longo do mês
            for (var i = 0; i < variablePurchases.Length; i++)
            {
                var (desc, min, max, tag) = variablePurchases[i];
                var day = Math.Min(daysInMonth, 2 + (i * 2) + rng.Next(0, 2));
                var amount = RoundMoney(min + (decimal)rng.NextDouble() * (max - min));
                var status = offset == 0 && day == today.Day ? "PENDING" : "POSTED";

                AddIfNotFuture(list, today, CreditAccountId, month, day, desc, amount, "DEBIT", null, tag, status);
            }
        }

        return list;
    }

    private Random CreateMonthRandom(DateOnly month, int salt) =>
        new(HashCode.Combine(seed, month.Year, month.Month, salt));

    private static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static void AddIfNotFuture(
        List<BankTransaction> target,
        DateOnly today,
        string accountId,
        DateOnly monthStart,
        int day,
        string description,
        decimal amount,
        string type,
        string? pluggyCategory,
        string tag,
        string status = "POSTED")
    {
        var clampedDay = Math.Min(day, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
        var bookingDate = new DateOnly(monthStart.Year, monthStart.Month, clampedDay);
        if (bookingDate > today)
        {
            return;
        }

        var id = $"demo-tx-{accountId}-{monthStart:yyyyMM}-{tag}";
        var utcDate = new DateTimeOffset(bookingDate.Year, bookingDate.Month, bookingDate.Day, 15, 0, 0, TimeSpan.Zero);

        target.Add(new BankTransaction(
            Id: id,
            AccountId: accountId,
            Date: utcDate,
            Description: description,
            Amount: amount,
            CurrencyCode: "BRL",
            Status: status,
            Type: type,
            Category: pluggyCategory,
            Balance: null,
            UpdatedAt: utcDate));
    }
}
