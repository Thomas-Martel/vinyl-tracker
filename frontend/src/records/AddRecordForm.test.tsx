import { afterEach, describe, expect, it, vi } from "vitest";
import type { CreateRecordResult } from "../api/records";
import type { CreateRecordRequest } from "../api/types";
import { chooseFormat, control, fill, formatOptions, labelled, submit } from "../test/form";
import { type Rendered, renderInto, settle } from "../test/render";
import { AddRecordForm } from "./AddRecordForm";

type OnAdd = (input: CreateRecordRequest) => Promise<CreateRecordResult>;

const savedResult: CreateRecordResult = {
  ok: true,
  record: {
    id: "019a8f3e-6c1d-7b2a-9f00-3c4d5e6f7a8b",
    artist: "Miles Davis",
    title: "Kind of Blue",
    year: null,
    format: null,
    country: null,
    catalogNumber: null,
    note: null,
    addedAt: "2026-12-03T14:05:12.345Z",
  },
};

describe("AddRecordForm", () => {
  let rendered: Rendered | undefined;
  afterEach(() => {
    rendered?.dispose();
    rendered = undefined;
  });

  function renderForm(onAdd: OnAdd = vi.fn<OnAdd>(async () => savedResult)) {
    rendered = renderInto(() => <AddRecordForm onAdd={onAdd} />);
    const form = rendered.container.querySelector("form");
    if (!form) throw new Error("No form rendered.");
    return { container: rendered.container, form, onAdd };
  }

  it("labels every field", () => {
    const { container } = renderForm();

    for (const label of [
      "Artist",
      "Title",
      "Year",
      "Format",
      "Country",
      "Catalog number",
      "Note",
    ]) {
      expect(labelled(container, label), label).toBeTruthy();
    }
  });

  it("requires artist and title only", () => {
    const { form } = renderForm();

    expect(control(form, "artist").required).toBe(true);
    expect(control(form, "title").required).toBe(true);
    for (const name of ["year", "country", "catalogNumber", "note"]) {
      expect(control(form, name).required, name).toBe(false);
    }
  });

  it("limits text to the lengths in data-model.md", () => {
    const { form } = renderForm();

    expect(control(form, "artist").maxLength).toBe(200);
    expect(control(form, "title").maxLength).toBe(200);
    expect(control(form, "country").maxLength).toBe(100);
    expect(control(form, "catalogNumber").maxLength).toBe(50);
    expect(control(form, "note").maxLength).toBe(2000);
  });

  it("uses a multi-line note and a numeric keyboard for the year", () => {
    const { form } = renderForm();

    expect(control(form, "note")).toBeInstanceOf(HTMLTextAreaElement);
    expect(control(form, "year").getAttribute("inputmode")).toBe("numeric");
  });

  it("offers no format, LP, EP and Single, with none chosen at first", async () => {
    const { container } = renderForm();

    expect(labelled(container, "Format").textContent?.trim()).toBe("None");
    expect(await formatOptions(container)).toEqual(["None", "LP", "EP", "Single"]);
  });

  it("sends the typed values to onAdd", async () => {
    const { container, form, onAdd } = renderForm();

    await fill(form, "artist", "Miles Davis");
    await fill(form, "title", "Kind of Blue");
    await fill(form, "year", "1959");
    await chooseFormat(container, "LP");
    await fill(form, "country", "US");
    await fill(form, "catalogNumber", "CL 1355");
    await fill(form, "note", "Original mono pressing\nSecond line");
    await submit(form);

    expect(onAdd).toHaveBeenCalledExactlyOnceWith({
      artist: "Miles Davis",
      title: "Kind of Blue",
      year: 1959,
      format: "LP",
      country: "US",
      catalogNumber: "CL 1355",
      note: "Original mono pressing\nSecond line",
    });
  });

  it("sends null for optional fields left empty", async () => {
    const { form, onAdd } = renderForm();

    await fill(form, "artist", "Björk");
    await fill(form, "title", "Debut");
    await submit(form);

    expect(onAdd).toHaveBeenCalledExactlyOnceWith({
      artist: "Björk",
      title: "Debut",
      year: null,
      format: null,
      country: null,
      catalogNumber: null,
      note: null,
    });
  });

  it("does not submit while a required field is empty", async () => {
    const { form, onAdd } = renderForm();

    await fill(form, "title", "Kind of Blue");
    await submit(form);

    expect(onAdd).not.toHaveBeenCalled();
  });

  describe("errors", () => {
    /** The error text shown in the field of the control named `name`, or "" when none shows. */
    function fieldError(form: HTMLFormElement, name: string): string {
      const field = control(form, name).closest('[data-slot="field"]');
      return field?.querySelector('[data-slot="field-error"]')?.textContent?.trim() ?? "";
    }

    function formError(container: HTMLElement): string {
      return container.querySelector('[role="alert"]')?.textContent?.trim() ?? "";
    }

    async function fillValid(form: HTMLFormElement) {
      await fill(form, "artist", "Miles Davis");
      await fill(form, "title", "Kind of Blue");
      await fill(form, "year", "1959");
      await fill(form, "note", "Mono");
    }

    it("shows server field errors under the matching fields and keeps the typed values", async () => {
      const { form } = renderForm(async () => ({
        ok: false,
        errors: { artist: ["Artist is required."], year: ["Year must be between 1948 and 2027."] },
      }));

      await fillValid(form);
      await submit(form);

      expect(fieldError(form, "artist")).toBe("Artist is required.");
      expect(fieldError(form, "year")).toBe("Year must be between 1948 and 2027.");
      expect(fieldError(form, "title")).toBe("");
      expect(control(form, "artist").getAttribute("aria-invalid")).toBe("true");
      expect(control(form, "artist").value).toBe("Miles Davis");
      expect(control(form, "title").value).toBe("Kind of Blue");
      expect(control(form, "year").value).toBe("1959");
      expect(control(form, "note").value).toBe("Mono");
    });

    it("clears a format error when another format is chosen", async () => {
      const { container, form } = renderForm(async () => ({
        ok: false,
        errors: { format: ["Format must be LP, EP or Single."], title: ["Title is required."] },
      }));
      await fillValid(form);
      await submit(form);
      expect(fieldError(form, "format")).toBe("Format must be LP, EP or Single.");

      await chooseFormat(container, "EP");

      expect(fieldError(form, "format")).toBe("");
      expect(fieldError(form, "title")).toBe("Title is required.");
    });

    it("clears a field's server error when that field is edited", async () => {
      const { form } = renderForm(async () => ({
        ok: false,
        errors: { artist: ["Artist is required."], title: ["Title is required."] },
      }));
      await fillValid(form);
      await submit(form);

      await fill(form, "artist", "Miles Davis Quintet");

      expect(fieldError(form, "artist")).toBe("");
      expect(control(form, "artist").getAttribute("aria-invalid")).not.toBe("true");
      expect(fieldError(form, "title")).toBe("Title is required.");
    });

    it.each(["late 60s", "1959.5", "-1959", "19 59"])(
      "sends the year %j as typed, so the server judges it with every other field",
      async (year) => {
        const { form, onAdd } = renderForm(
          vi.fn<OnAdd>(async () => ({
            ok: false,
            errors: { year: ["Year must be between 1948 and 2027."] },
          })),
        );
        await fillValid(form);

        await fill(form, "year", year);
        await submit(form);

        expect(onAdd).toHaveBeenCalledWith(expect.objectContaining({ year }));
        expect(fieldError(form, "year")).toBe("Year must be between 1948 and 2027.");
        expect(control(form, "year").value).toBe(year);
      },
    );

    it("shows every field the server rejects when the year is not a whole number", async () => {
      const { form } = renderForm(async () => ({
        ok: false,
        errors: {
          artist: ["Artist is required."],
          year: ["Year must be between 1948 and 2027."],
        },
      }));
      await fill(form, "artist", "   ");
      await fill(form, "title", "Kind of Blue");
      await fill(form, "year", "late 60s");

      await submit(form);

      expect(fieldError(form, "artist")).toBe("Artist is required.");
      expect(fieldError(form, "year")).toBe("Year must be between 1948 and 2027.");
    });

    it("accepts a year with surrounding spaces", async () => {
      const { form, onAdd } = renderForm();
      await fillValid(form);

      await fill(form, "year", " 1959 ");
      await submit(form);

      expect(onAdd).toHaveBeenCalledWith(expect.objectContaining({ year: 1959 }));
    });

    it("shows a general failure above the button and keeps the typed values", async () => {
      const { container, form } = renderForm(async () => ({
        ok: false,
        error: "The record could not be saved. Please try again.",
      }));
      await fillValid(form);

      await submit(form);

      expect(formError(container)).toBe("The record could not be saved. Please try again.");
      expect(control(form, "artist").value).toBe("Miles Davis");
      expect(control(form, "note").value).toBe("Mono");
    });
  });

  describe("saving", () => {
    function deferred() {
      let resolve: (result: CreateRecordResult) => void = () => {};
      const promise = new Promise<CreateRecordResult>((r) => {
        resolve = r;
      });
      return { promise, resolve };
    }

    function button(form: HTMLFormElement) {
      const element = form.querySelector<HTMLButtonElement>('button[type="submit"]');
      if (!element) throw new Error("No submit button.");
      return element;
    }

    it("reads Saving… and is disabled until the save finishes", async () => {
      const save = deferred();
      const { form } = renderForm(() => save.promise);
      await fill(form, "artist", "Miles Davis");
      await fill(form, "title", "Kind of Blue");

      await submit(form);

      expect(button(form).textContent?.trim()).toBe("Saving…");
      expect(button(form).disabled).toBe(true);

      save.resolve({ ok: false, error: "The record could not be saved. Please try again." });
      await settle();

      expect(button(form).textContent?.trim()).toBe("Add record");
      expect(button(form).disabled).toBe(false);
    });

    it("resets the form and confirms the saved title on success", async () => {
      const { container, form } = renderForm(async () => ({
        ok: true,
        record: { ...savedResult.record, title: "Kind of Blue" },
      }));
      await fill(form, "artist", "Miles Davis");
      await fill(form, "title", "  Kind of Blue ");
      await fill(form, "year", "1959");
      await chooseFormat(container, "LP");
      await fill(form, "note", "Mono");

      await submit(form);

      expect(container.querySelector('[role="status"]')?.textContent?.trim()).toBe(
        "Saved Kind of Blue",
      );
      for (const name of ["artist", "title", "year", "country", "catalogNumber", "note"]) {
        expect(control(form, name).value, name).toBe("");
      }
      expect(labelled(container, "Format").textContent?.trim()).toBe("None");
      expect(button(form).textContent?.trim()).toBe("Add record");
    });

    it("ignores a second submit while the first save is running", async () => {
      const save = deferred();
      const onAdd = vi.fn<OnAdd>(() => save.promise);
      const { form } = renderForm(onAdd);
      await fill(form, "artist", "Miles Davis");
      await fill(form, "title", "Kind of Blue");

      form.requestSubmit();
      await settle();
      form.requestSubmit(); // e.g. Enter in a field: not stopped by the disabled button
      await settle();

      expect(onAdd).toHaveBeenCalledOnce();
      save.resolve(savedResult);
      await settle();
    });

    it("hides the saved confirmation once the collector starts the next record", async () => {
      const { container, form } = renderForm(async () => savedResult);
      await fill(form, "artist", "Miles Davis");
      await fill(form, "title", "Kind of Blue");
      await submit(form);
      expect(container.querySelector('[role="status"]')?.textContent?.trim()).toBe(
        "Saved Kind of Blue",
      );

      await fill(form, "artist", "J");

      expect(container.querySelector('[role="status"]')?.textContent?.trim()).toBe("");
    });

    it("does not confirm a save that failed", async () => {
      const { container, form } = renderForm(async () => ({
        ok: false,
        errors: { title: ["Title is required."] },
      }));
      await fill(form, "artist", "Miles Davis");
      await fill(form, "title", "x");

      await submit(form);

      expect(container.querySelector('[role="status"]')?.textContent?.trim() ?? "").toBe("");
    });
  });
});
