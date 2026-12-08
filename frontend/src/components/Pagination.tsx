interface Props {
  page: number;
  pageSize: number;
  totalCount: number;
  disabled: boolean;
  onPage: (page: number) => void;
  onPageSize: (size: number) => void;
}

export default function Pagination({ page, pageSize, totalCount, disabled, onPage, onPageSize }: Props) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  return (
    <nav className="pager" aria-label="Pagination">
      <label className="inline">
        <span>Rows</span>
        <select value={pageSize} disabled={disabled} onChange={(e) => onPageSize(Number(e.target.value))}>
          {[10, 20, 50].map((n) => <option key={n} value={n}>{n}</option>)}
        </select>
      </label>
      <span className="pager-status" aria-live="polite">Page {page} of {totalPages}</span>
      <div className="pager-buttons">
        <button className="btn" onClick={() => onPage(page - 1)} disabled={disabled || page <= 1}>Previous</button>
        <button className="btn" onClick={() => onPage(page + 1)} disabled={disabled || page >= totalPages}>Next</button>
      </div>
    </nav>
  );
}
