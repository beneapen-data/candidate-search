import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { api, ApiError } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import FilterPanel, { draftError, emptyDraft, type Draft } from "../components/FilterPanel";
import Pagination from "../components/Pagination";
import ResultsTable from "../components/ResultsTable";
import type { PagedResult, SortField } from "../types";

// The URL is the source of truth for what was searched, so reloads, back/forward and shared links all work.
const FILTER_KEYS = ["minAge", "maxAge", "gender", "location", "education", "createdFrom", "createdTo", "lastLoginFrom", "lastLoginTo"] as const;
const KEEP_ON_SEARCH = ["sortBy", "sortOrder", "pageSize"] as const;

function draftFromParams(p: URLSearchParams): Draft {
  return {
    minAge: p.get("minAge") ?? "",
    maxAge: p.get("maxAge") ?? "",
    gender: p.get("gender") ?? "",
    location: p.get("location") ?? "",
    education: (p.get("education") ?? "").split(",").filter(Boolean),
    createdFrom: p.get("createdFrom") ?? "",
    createdTo: p.get("createdTo") ?? "",
    lastLoginFrom: p.get("lastLoginFrom") ?? "",
    lastLoginTo: p.get("lastLoginTo") ?? "",
  };
}

function paramsFromDraft(d: Draft, current: URLSearchParams): URLSearchParams {
  const next = new URLSearchParams();
  for (const k of KEEP_ON_SEARCH) {
    const v = current.get(k);
    if (v) next.set(k, v);
  }
  const values: Record<(typeof FILTER_KEYS)[number], string> = {
    ...d,
    education: d.education.join(","),
  };
  for (const k of FILTER_KEYS) {
    const v = values[k].trim();
    if (v) next.set(k, v);
  }
  return next;
}

interface State {
  loading: boolean;
  error: string | null;
  data: PagedResult | null;
}

export default function SearchPage() {
  const { logout } = useAuth();
  const [params, setParams] = useSearchParams();
  const paramsKey = params.toString();
  const [draft, setDraft] = useState<Draft>(() => draftFromParams(params));
  const [state, setState] = useState<State>({ loading: true, error: null, data: null });
  const [reload, setReload] = useState(0);

  const page = Math.max(1, Number(params.get("page")) || 1);
  const pageSize = [10, 20, 50].includes(Number(params.get("pageSize"))) ? Number(params.get("pageSize")) : 20;
  const sortBy = (["createdAt", "lastLoginAt", "age"].includes(params.get("sortBy") ?? "") ? params.get("sortBy") : "createdAt") as SortField;
  const sortOrder = params.get("sortOrder") === "asc" ? "asc" : "desc";

  useEffect(() => {
    setDraft(draftFromParams(new URLSearchParams(paramsKey)));
  }, [paramsKey]);

  // Aborting the previous request drops stale responses when searches overlap.
  useEffect(() => {
    const q = new URLSearchParams(paramsKey);
    const query = new URLSearchParams();
    for (const k of [...FILTER_KEYS, "sortBy", "sortOrder"]) {
      const v = q.get(k);
      if (v) query.set(k, v);
    }
    query.set("page", String(page));
    query.set("pageSize", String(pageSize));

    const ctrl = new AbortController();
    setState((s) => ({ ...s, loading: true, error: null }));
    api
      .search(query, ctrl.signal)
      .then((data) => setState({ loading: false, error: null, data }))
      .catch((err: unknown) => {
        if (err instanceof DOMException && err.name === "AbortError") return;
        // 401 is handled globally in the API client.
        if (err instanceof ApiError && err.status === 401) return;
        setState((s) => ({ ...s, loading: false, error: err instanceof ApiError ? err.message : "Something went wrong while searching." }));
      });
    return () => ctrl.abort();
  }, [paramsKey, page, pageSize, reload]);

  const update = (mutate: (p: URLSearchParams) => void) => {
    const next = new URLSearchParams(params);
    mutate(next);
    setParams(next);
  };

  const onSearch = () => {
    if (!draftError(draft)) setParams(paramsFromDraft(draft, params));
  };
  const onReset = () => {
    setDraft(emptyDraft);
    setParams(new URLSearchParams());
  };
  const onSort = (field: SortField) =>
    update((p) => {
      p.set("sortBy", field);
      p.set("sortOrder", field === sortBy && sortOrder === "desc" ? "asc" : "desc");
      p.delete("page");
    });
  const onPage = (n: number) => update((p) => (n <= 1 ? p.delete("page") : p.set("page", String(n))));
  const onPageSize = (n: number) => update((p) => { p.set("pageSize", String(n)); p.delete("page"); });

  const { data, loading, error } = state;
  const hasFilters = FILTER_KEYS.some((k) => params.get(k));

  return (
    <>
      <header className="topbar">
        <h1>Candidate search</h1>
        <button className="btn" onClick={logout}>Sign out</button>
      </header>

      <main className="layout">
        <aside>
          <FilterPanel draft={draft} onChange={setDraft} onSearch={onSearch} onReset={onReset} busy={loading} />
        </aside>

        <section className="results" aria-busy={loading}>
          <div className="results-head" aria-live="polite">
            {data && <strong>{data.totalCount.toLocaleString()} {data.totalCount === 1 ? "candidate" : "candidates"}</strong>}
            {loading && <span className="muted">Searching…</span>}
          </div>

          {error && (
            <div role="alert" className="alert block">
              <p>{error}</p>
              <button className="btn" onClick={() => setReload((n) => n + 1)}>Try again</button>
            </div>
          )}

          {!data && loading && <div className="skeleton" aria-hidden="true" />}

          {data && data.items.length > 0 && (
            <div className={loading ? "dim" : undefined}>
              <ResultsTable items={data.items} sortBy={sortBy} sortOrder={sortOrder} onSort={onSort} />
              <Pagination page={page} pageSize={pageSize} totalCount={data.totalCount} disabled={loading} onPage={onPage} onPageSize={onPageSize} />
            </div>
          )}

          {data && data.items.length === 0 && !error && (
            <div className="empty">
              {data.totalCount > 0 ? (
                <>
                  <p><strong>That page is past the last result.</strong></p>
                  <button className="btn primary" onClick={() => onPage(1)}>Back to page 1</button>
                </>
              ) : (
                <>
                  <p><strong>No candidates match your filters.</strong></p>
                  <p className="muted">Widen the age range, remove an education, or clear the location.</p>
                  {hasFilters && <button className="btn primary" onClick={onReset}>Reset filters</button>}
                </>
              )}
            </div>
          )}
        </section>
      </main>
    </>
  );
}
