import { action } from "solid-js";
import { type CreateRecordResult, createRecord } from "../api/records";
import type { CreateRecordRequest } from "../api/types";

/**
 * The collector's collection: the state and the actions that change it (research.md R7).
 * Create it inside a component, so its reactive state belongs to that component.
 */
export function createCollection() {
  const addRecord = action(function* (input: CreateRecordRequest) {
    const result = (yield createRecord(input)) as CreateRecordResult;
    return result;
  });

  return { addRecord };
}
