import type { CategoryTotal } from "../types/api";
import { formatMoney } from "../utils/format";

const BAR_COLORS = [
  "#2563eb",
  "#0891b2",
  "#7c3aed",
  "#d97706",
  "#dc2626",
  "#059669",
  "#db2777",
  "#4f46e5",
  "#65a30d",
  "#64748b",
];

type Props = {
  items: CategoryTotal[];
  emptyMessage?: string;
  onSelectCategory?: (category: string) => void;
};

export function CategoryChart({
  items,
  emptyMessage = "Sem despesas categorizadas neste mês.",
  onSelectCategory,
}: Props) {
  if (items.length === 0) {
    return <p className="muted">{emptyMessage}</p>;
  }

  const maxTotal = Math.max(...items.map((item) => item.total), 1);

  return (
    <div className="chart-list" role="list" aria-label="Totais por categoria">
      {items.map((item, index) => {
        const widthPercent = Math.max(4, Math.round((item.total / maxTotal) * 100));
        const color = BAR_COLORS[index % BAR_COLORS.length];

        const content = (
          <>
            <div className="chart-row-header">
              <span className="chart-category">
                <span className="chart-dot" style={{ backgroundColor: color }} />
                {item.category}
                <span className="chart-count">({item.count})</span>
              </span>
              <span className="chart-value">
                {formatMoney(item.total)}{" "}
                <span className="chart-share">{item.sharePercent.toFixed(1)}%</span>
              </span>
            </div>
            <div className="chart-track">
              <div
                className="chart-bar"
                style={{ width: `${widthPercent}%`, backgroundColor: color }}
              />
            </div>
          </>
        );

        if (onSelectCategory) {
          return (
            <button
              type="button"
              className="chart-row chart-row-clickable"
              key={item.category}
              onClick={() => onSelectCategory(item.category)}
              title={`Ver transações de ${item.category}`}
            >
              {content}
            </button>
          );
        }

        return (
          <div className="chart-row" key={item.category} role="listitem">
            {content}
          </div>
        );
      })}
    </div>
  );
}
