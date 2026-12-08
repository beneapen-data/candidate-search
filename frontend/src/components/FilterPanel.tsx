import type { FormEvent } from "react";
import { EDUCATION_OPTIONS, GENDER_OPTIONS } from "../types";

export interface Draft {
  minAge: string;
  maxAge: string;
  gender: string;
  location: string;
  education: string[];
  createdFrom: string;
  createdTo: string;
  lastLoginFrom: string;
  lastLoginTo: string;
}

export const emptyDraft: Draft = {
  minAge: "", maxAge: "", gender: "", location: "", education: [],
  createdFrom: "", createdTo: "", lastLoginFrom: "", lastLoginTo: "",
};

export function draftError(d: Draft): string | null {
  if (d.minAge && d.maxAge && Number(d.minAge) > Number(d.maxAge)) return "Minimum age can't be higher than maximum age.";
  if (d.createdFrom && d.createdTo && d.createdFrom > d.createdTo) return "Created: the start date is after the end date.";
  if (d.lastLoginFrom && d.lastLoginTo && d.lastLoginFrom > d.lastLoginTo) return "Last login: the start date is after the end date.";
  return null;
}

interface Props {
  draft: Draft;
  onChange: (d: Draft) => void;
  onSearch: () => void;
  onReset: () => void;
  busy: boolean;
}

export default function FilterPanel({ draft, onChange, onSearch, onReset, busy }: Props) {
  const set = <K extends keyof Draft>(key: K, value: Draft[K]) => onChange({ ...draft, [key]: value });
  const error = draftError(draft);

  const toggleEducation = (value: string) =>
    set("education", draft.education.includes(value) ? draft.education.filter((v) => v !== value) : [...draft.education, value]);

  function submit(e: FormEvent) {
    e.preventDefault();
    if (!error) onSearch();
  }

  return (
    <form className="filters" onSubmit={submit} aria-label="Candidate filters">
      <fieldset>
        <legend>Age</legend>
        <div className="pair">
          <input type="number" min={0} max={150} inputMode="numeric" placeholder="25" aria-label="Minimum age"
            value={draft.minAge} onChange={(e) => set("minAge", e.target.value)} />
          <span aria-hidden="true">to</span>
          <input type="number" min={0} max={150} inputMode="numeric" placeholder="32" aria-label="Maximum age"
            value={draft.maxAge} onChange={(e) => set("maxAge", e.target.value)} />
        </div>
      </fieldset>

      <label className="field">
        <span>Gender</span>
        <select value={draft.gender} onChange={(e) => set("gender", e.target.value)}>
          <option value="">Any</option>
          {GENDER_OPTIONS.map((g) => <option key={g} value={g}>{g}</option>)}
        </select>
      </label>

      <label className="field">
        <span>Location</span>
        <input type="text" placeholder="Kochi" value={draft.location} onChange={(e) => set("location", e.target.value)} />
      </label>

      <fieldset>
        <legend>Education</legend>
        <div className="chips">
          {EDUCATION_OPTIONS.map((opt) => (
            <label key={opt} className="chip">
              <input type="checkbox" checked={draft.education.includes(opt)} onChange={() => toggleEducation(opt)} />
              <span>{opt}</span>
            </label>
          ))}
        </div>
      </fieldset>

      <fieldset>
        <legend>Profile created</legend>
        <div className="dates">
          <label className="date-row">
            <span>From</span>
            <input type="date" value={draft.createdFrom} onChange={(e) => set("createdFrom", e.target.value)} />
          </label>
          <label className="date-row">
            <span>To</span>
            <input type="date" value={draft.createdTo} onChange={(e) => set("createdTo", e.target.value)} />
          </label>
        </div>
      </fieldset>

      <fieldset>
        <legend>Last login</legend>
        <div className="dates">
            <label className="date-row">
            <span>From</span>
               <input type="date" value={draft.createdFrom} onChange={(e) => set("createdFrom", e.target.value)} />
            </label>
            <label className="date-row">
            <span>To</span>
               <input type="date" value={draft.createdTo} onChange={(e) => set("createdTo", e.target.value)} />
            </label>
        </div>
        <p className="hint">Candidates who have never logged in are left out when either date is set.</p>
      </fieldset>

      {error && <p role="alert" className="alert">{error}</p>}

      <div className="actions">
        <button type="submit" className="btn primary" disabled={busy || !!error}>Search</button>
        <button type="button" className="btn" onClick={onReset} disabled={busy}>Reset</button>
      </div>
    </form>
  );
}
