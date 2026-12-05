import { afterEach, describe, expect, it } from "vitest";
import type { RecordResponse } from "../api/types";
import { type Rendered, renderInto } from "../test/render";
import { RecordList } from "./RecordList";

const kindOfBlue: RecordResponse = {
  id: "019a8f3e-6c1d-7b2a-9f00-3c4d5e6f7a8b",
  artist: "Miles Davis",
  title: "Kind of Blue",
  year: 1959,
  format: "LP",
  country: "US",
  catalogNumber: "CL 1355",
  note: "Original mono pressing",
  addedAt: "2026-12-03T14:05:12.345Z",
};

const debut: RecordResponse = {
  id: "019a8f3d-0000-7000-8000-000000000001",
  artist: "Björk",
  title: "Debut",
  year: null,
  format: null,
  country: null,
  catalogNumber: null,
  note: null,
  addedAt: "2026-12-03T13:59:00.000Z",
};

describe("RecordList", () => {
  let rendered: Rendered | undefined;
  afterEach(() => {
    rendered?.dispose();
    rendered = undefined;
  });

  function renderList(records: RecordResponse[]) {
    rendered = renderInto(() => <RecordList records={records} />);
    return rendered.container;
  }

  function cells(row: Element): string[] {
    return [...row.querySelectorAll("th, td")].map((cell) => cell.textContent ?? "");
  }

  it("has a column for every field", () => {
    const container = renderList([kindOfBlue]);

    const header = container.querySelector("thead tr");
    expect(header && cells(header)).toEqual([
      "Artist",
      "Title",
      "Year",
      "Format",
      "Country",
      "Catalog number",
      "Note",
    ]);
  });

  it("shows one row per record, in the order given, with every field", () => {
    const container = renderList([kindOfBlue, debut]);

    const rows = [...container.querySelectorAll("tbody tr")];
    expect(rows.map(cells)).toEqual([
      ["Miles Davis", "Kind of Blue", "1959", "LP", "US", "CL 1355", "Original mono pressing"],
      ["Björk", "Debut", "", "", "", "", ""],
    ]);
  });

  it("keeps a note's line breaks", () => {
    const container = renderList([{ ...kindOfBlue, note: "First line\nSecond line" }]);

    const note = container.querySelector("tbody td.record-note");
    expect(note?.textContent).toBe("First line\nSecond line");
  });

  it("shows text exactly as stored", () => {
    const container = renderList([{ ...debut, artist: "坂本龍一", title: "<b>Ongaku</b>" }]);

    const row = container.querySelector("tbody tr");
    expect(row && cells(row).slice(0, 2)).toEqual(["坂本龍一", "<b>Ongaku</b>"]);
    expect(container.querySelector("tbody b")).toBeNull();
  });

  it("shows the empty state, with a prompt to add the first record, and no table", () => {
    const container = renderList([]);

    expect(container.textContent).toContain("Your collection is empty");
    expect(container.textContent).toContain("Add your first record");
    expect(container.querySelector("table")).toBeNull();
  });
});
