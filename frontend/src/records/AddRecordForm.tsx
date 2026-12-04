import type { JSX } from "@solidjs/web";
import { Button } from "@ui-sdk/solid/button";
import { Field, FieldError, FieldLabel } from "@ui-sdk/solid/field";
import { Input } from "@ui-sdk/solid/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@ui-sdk/solid/select";
import { Textarea } from "@ui-sdk/solid/textarea";
import { action, createOptimistic, createSignal, For, Show } from "solid-js";
import type { CreateRecordResult, FieldErrors } from "../api/records";
import type { CreateRecordRequest, RecordFormat } from "../api/types";

export interface AddRecordFormProps {
  /** Saves the record; the form shows the result. */
  onAdd: (input: CreateRecordRequest) => Promise<CreateRecordResult>;
}

const formats = [
  { value: "", label: "None" },
  { value: "LP", label: "LP" },
  { value: "EP", label: "EP" },
  { value: "Single", label: "Single" },
];

/** Same rule and message as the API (data-model.md Record.Year); the API stays the authority. */
function yearRangeMessage(): string {
  return `Year must be between 1948 and ${new Date().getUTCFullYear() + 1}.`;
}

/** Optional text: empty becomes null (the API also trims and turns blank into null). */
function optional(data: FormData, name: string): string | null {
  const value = String(data.get(name) ?? "");
  return value === "" ? null : value;
}

/** The typed values, or the year error when the year is not a whole number. */
function readInput(
  form: HTMLFormElement,
): { input: CreateRecordRequest } | { errors: FieldErrors } {
  const data = new FormData(form);
  const year = String(data.get("year") ?? "").trim();
  if (year !== "" && !/^\d+$/.test(year)) {
    return { errors: { year: [yearRangeMessage()] } };
  }
  const input: CreateRecordRequest = {
    artist: String(data.get("artist") ?? ""),
    title: String(data.get("title") ?? ""),
    year: year === "" ? null : Number(year),
    format: optional(data, "format") as RecordFormat | null,
    country: optional(data, "country"),
    catalogNumber: optional(data, "catalogNumber"),
    note: optional(data, "note"),
  };
  return { input };
}

/** The add-record form (US1). Inputs are uncontrolled; the browser holds what was typed. */
export function AddRecordForm(props: AddRecordFormProps) {
  const [errors, setErrors] = createSignal<FieldErrors>({});
  const [formError, setFormError] = createSignal("");
  const [savedMessage, setSavedMessage] = createSignal("");
  // A process affordance: true while a save runs, back to false when the action completes.
  const [saving, setSaving] = createOptimistic(false);

  /** Editing a field clears its server error, so the field uses native validation again. */
  function clearError(name: string) {
    if (errors()[name]) {
      setErrors(({ [name]: _, ...rest }) => rest);
    }
  }

  const save = action(function* (form: HTMLFormElement, input: CreateRecordRequest) {
    setSaving(true);
    const result = (yield props.onAdd(input)) as CreateRecordResult;
    if (result.ok) {
      form.reset();
      setSavedMessage(`Saved ${result.record.title}`);
    } else if ("errors" in result) {
      setErrors(result.errors);
    } else {
      setFormError(result.error);
    }
  });

  function onSubmit(event: SubmitEvent & { currentTarget: HTMLFormElement }) {
    event.preventDefault();
    if (saving()) return;
    setFormError("");
    setSavedMessage("");
    const read = readInput(event.currentTarget);
    if ("errors" in read) {
      setErrors(read.errors);
      return;
    }
    setErrors({});
    void save(event.currentTarget, read.input);
  }

  function onInput(event: InputEvent) {
    setSavedMessage("");
    clearError((event.target as HTMLInputElement).name);
  }

  /** A labelled field that also shows the server's message for it. */
  function RecordField(fieldProps: { name: string; label: string; children: JSX.Element }) {
    const message = () => errors()[fieldProps.name]?.join(" ");
    return (
      <Field name={fieldProps.name} invalid={message() ? true : undefined}>
        <FieldLabel>{fieldProps.label}</FieldLabel>
        {fieldProps.children}
        <FieldError>{(state) => message() || state.message}</FieldError>
      </Field>
    );
  }

  return (
    <form class="add-record" onSubmit={onSubmit} onInput={onInput}>
      <h2>Add a record</h2>
      <RecordField name="artist" label="Artist">
        <Input required maxlength={200} autocomplete="off" />
      </RecordField>
      <RecordField name="title" label="Title">
        <Input required maxlength={200} autocomplete="off" />
      </RecordField>
      <RecordField name="year" label="Year">
        <Input inputmode="numeric" autocomplete="off" />
      </RecordField>
      <RecordField name="format" label="Format">
        <Select items={formats} defaultValue="" onValueChange={() => clearError("format")}>
          <SelectTrigger>
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <For each={formats}>
              {(format) => <SelectItem value={format.value}>{format.label}</SelectItem>}
            </For>
          </SelectContent>
        </Select>
      </RecordField>
      <RecordField name="country" label="Country">
        <Input maxlength={100} autocomplete="off" />
      </RecordField>
      <RecordField name="catalogNumber" label="Catalog number">
        <Input maxlength={50} autocomplete="off" />
      </RecordField>
      <RecordField name="note" label="Note">
        <Textarea maxlength={2000} rows={3} />
      </RecordField>
      <Show when={formError()}>
        <p class="form-error" role="alert">
          {formError()}
        </p>
      </Show>
      <Button type="submit" disabled={saving()}>
        {saving() ? "Saving…" : "Add record"}
      </Button>
      <p class="form-status" role="status">
        {savedMessage()}
      </p>
    </form>
  );
}
