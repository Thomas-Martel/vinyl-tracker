// Shapes of the Records REST API (specs/001-add-vinyl-records/contracts/records-api.md).

export type RecordFormat = "LP" | "EP" | "Single";

/** One record as the API returns it. Absent optional values are null, never omitted. */
export interface RecordResponse {
  id: string;
  artist: string;
  title: string;
  year: number | null;
  format: RecordFormat | null;
  country: string | null;
  catalogNumber: string | null;
  note: string | null;
  /** ISO 8601 UTC timestamp. */
  addedAt: string;
}

/** Body of POST /api/records. Missing optional properties are treated as null. */
export interface CreateRecordRequest {
  artist: string;
  title: string;
  year?: number | null;
  format?: RecordFormat | null;
  country?: string | null;
  catalogNumber?: string | null;
  note?: string | null;
}

/** RFC 9457 problem details; `errors` is present for validation failures, keyed by field. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}
