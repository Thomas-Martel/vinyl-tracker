import { action, createMemo, refresh } from "solid-js";
import { type CreateRecordResult, createRecord, listRecords } from "../api/records";
import type { CreateRecordRequest } from "../api/types";

/**
 * The collector's collection: the state and the actions that change it (research.md R7).
 * Create it inside a component, so its reactive state belongs to that component.
 */
export function createCollection() {
  /** The whole collection, newest first; an async memo, read inside `<Loading>`/`<Errored>`. */
  const records = createMemo(() => listRecords());

  const addRecord = action(function* (input: CreateRecordRequest) {
    const result = (yield createRecord(input)) as CreateRecordResult;
    if (result.ok) {
      // Re-ask the server for the list, so the new record shows first (FR-014).
      refresh(records);
    }
    return result;
  });

  return { records, addRecord };
}
