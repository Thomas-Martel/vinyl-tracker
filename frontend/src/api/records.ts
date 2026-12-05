import type { CreateRecordRequest, ProblemDetails, RecordResponse } from "./types";

/** Field errors keyed by request property name, as the API reports them. */
export type FieldErrors = Record<string, string[]>;

export type CreateRecordResult =
  | { ok: true; record: RecordResponse }
  | { ok: false; errors: FieldErrors }
  | { ok: false; error: string };

const saveFailed = "The record could not be saved. Please try again.";

/** POST /api/records (contracts/records-api.md). Never throws: every outcome is a result. */
export async function createRecord(input: CreateRecordRequest): Promise<CreateRecordResult> {
  let response: Response;
  try {
    response = await fetch("/api/records", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(input),
    });
  } catch {
    return { ok: false, error: saveFailed };
  }

  if (response.status === 201) {
    const record = (await response.json().catch(() => null)) as RecordResponse | null;
    return record ? { ok: true, record } : { ok: false, error: saveFailed };
  }

  if (response.status === 400) {
    const problem = (await response.json().catch(() => ({}))) as ProblemDetails;
    if (problem.errors && Object.keys(problem.errors).length > 0) {
      return { ok: false, errors: problem.errors };
    }
    return { ok: false, error: "The record could not be saved: the request was not valid." };
  }

  return { ok: false, error: saveFailed };
}

const loadFailed = "Your collection could not be loaded. Please reload the page.";

/**
 * GET /api/records: the whole collection, newest first (contracts/records-api.md).
 * Throws an Error with a user-facing message, so an `<Errored>` boundary can show it.
 */
export async function listRecords(): Promise<RecordResponse[]> {
  let response: Response;
  try {
    response = await fetch("/api/records");
  } catch {
    throw new Error(loadFailed);
  }
  if (!response.ok) {
    throw new Error(loadFailed);
  }
  return (await response.json().catch(() => {
    throw new Error(loadFailed);
  })) as RecordResponse[];
}
