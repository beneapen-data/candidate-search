import type { Candidate, SortField } from "../types";

interface Props {
  items: Candidate[];
  sortBy: SortField;
  sortOrder: "asc" | "desc";
  onSort: (field: SortField) => void;
}

function formatDate(iso: string): string {
  const [y, m, d] = iso.split("-").map(Number);
  return new Date(y, m - 1, d).toLocaleDateString(undefined, { day: "numeric", month: "short", year: "numeric" });
}

export default function ResultsTable({ items, sortBy, sortOrder, onSort }: Props) {
  const header = (field: SortField, label: string) => (
    <th scope="col" aria-sort={sortBy === field ? (sortOrder === "asc" ? "ascending" : "descending") : "none"} className="num-col">
      <button className="sort" onClick={() => onSort(field)}>
        {label}
        <span aria-hidden="true" className="caret">{sortBy === field ? (sortOrder === "asc" ? "▲" : "▼") : ""}</span>
      </button>
    </th>
  );

  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th scope="col">Name</th>
            {header("age", "Age")}
            <th scope="col">Education</th>
            <th scope="col">Location</th>
            <th scope="col">Gender</th>
            {header("createdAt", "Created")}
            {header("lastLoginAt", "Last login")}
          </tr>
        </thead>
        <tbody>
          {items.map((c) => (
            <tr key={c.id}>
              <th scope="row">{c.name}</th>
              <td className="num-col">{c.age ?? "–"}</td>
              <td>{c.education ? <span className="tag">{c.education}</span> : "–"}</td>
              <td>{c.location ?? "–"}</td>
              <td>{c.gender ?? "–"}</td>
              <td className="num-col">{formatDate(c.createdAt)}</td>
              <td className="num-col">{c.lastLoginAt ? formatDate(c.lastLoginAt) : <span className="muted">Never</span>}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
