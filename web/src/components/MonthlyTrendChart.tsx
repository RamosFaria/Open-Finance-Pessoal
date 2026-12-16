import type { MonthlyTrendPoint } from "../types/api";
import { formatMoney } from "../utils/format";

const SHORT_MONTHS = ["Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez"];

function shortLabel(month: string): string {
  const [y, m] = month.split("-");
  const idx = Number(m) - 1;
  return `${SHORT_MONTHS[idx] ?? m}/${y.slice(2)}`;
}

type Props = {
  points: MonthlyTrendPoint[];
  selectedMonth: string;
  onSelectMonth: (month: string) => void;
};

export function MonthlyTrendChart({ points, selectedMonth, onSelectMonth }: Props) {
  if (points.length === 0) {
    return <p className="muted">Sem dados mensais disponíveis.</p>;
  }

  const maxValue = Math.max(
    ...points.flatMap((p) => [p.income, p.expenses]),
    1,
  );

  return (
    <div className="trend-wrap">
      <div className="trend-legend">
        <span className="legend-item">
          <span className="chart-dot" style={{ backgroundColor: "#059669" }} />
          Receitas
        </span>
        <span className="legend-item">
          <span className="chart-dot" style={{ backgroundColor: "#dc2626" }} />
          Despesas
        </span>
        <span className="muted small">Clique em um mês para detalhar</span>
      </div>

      <div className="trend-grid" role="list" aria-label="Evolução mensal">
        {points.map((p) => {
          const incomeH = p.income > 0 ? Math.max(6, Math.round((p.income / maxValue) * 100)) : 0;
          const expenseH = p.expenses > 0 ? Math.max(6, Math.round((p.expenses / maxValue) * 100)) : 0;
          const isSelected = p.month === selectedMonth;

          return (
            <button
              type="button"
              key={p.month}
              className={isSelected ? "trend-col trend-col-active" : "trend-col"}
              onClick={() => onSelectMonth(p.month)}
              title={`${shortLabel(p.month)} — Receitas: ${formatMoney(p.income)} | Despesas: ${formatMoney(p.expenses)} | Balanço: ${formatMoney(p.net)}`}
            >
              <div className="trend-bars">
                <div className="trend-bar-slot">
                  <div
                    className="trend-bar trend-bar-income"
                    style={{ height: `${incomeH}%` }}
                  />
                </div>
                <div className="trend-bar-slot">
                  <div
                    className="trend-bar trend-bar-expense"
                    style={{ height: `${expenseH}%` }}
                  />
                </div>
              </div>
              <span className="trend-month">{shortLabel(p.month)}</span>
              <span className={`trend-net ${p.net >= 0 ? "text-income" : "text-expense"}`}>
                {p.net >= 0 ? "+" : ""}
                {formatMoney(p.net)}
              </span>
            </button>
          );
        })}
      </div>
    </div>
  );
}
