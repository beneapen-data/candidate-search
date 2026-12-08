export interface Candidate {
  id: number;
  name: string;
  age: number | null;
  gender: string | null;
  education: string | null;
  location: string | null;
  createdAt: string; // yyyy-MM-dd
  lastLoginAt: string | null;
}

export interface PagedResult {
  page: number;
  pageSize: number;
  totalCount: number;
  items: Candidate[];
}

export const EDUCATION_OPTIONS = ["B.Tech", "M.Tech", "MBA", "MCA", "PhD", "BCA", "B.Sc", "M.Sc"] as const;
export const GENDER_OPTIONS = ["Male", "Female", "Other"] as const;
export type SortField = "createdAt" | "lastLoginAt" | "age";
