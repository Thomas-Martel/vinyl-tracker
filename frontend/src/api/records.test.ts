import { afterEach, describe, expect, it, vi } from "vitest";
import { createRecord, listRecords } from "./records";
import type { CreateRecordRequest, RecordResponse } from "./types";

const input: CreateRecordRequest = {
  artist: "Miles Davis",
  title: "Kind of Blue",
  year: 1959,
  format: "LP",
  country: "US",
  catalogNumber: "CL 1355",
  note: "Original mono pressing",
};

const saved: RecordResponse = {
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

function stubFetch(response: Response | Error) {
  const fetchMock = vi.fn(async () => {
    if (response instanceof Error) throw response;
    return response;
  });
  vi.stubGlobal("fetch", fetchMock);
  return fetchMock;
}

function json(status: number, body: unknown, contentType = "application/json") {
  return new Response(JSON.stringify(body), { status, headers: { "Content-Type": contentType } });
}

describe("createRecord", () => {
  afterEach(() => vi.unstubAllGlobals());

  it("POSTs the input as JSON to /api/records", async () => {
    const fetchMock = stubFetch(json(201, saved));

    await createRecord(input);

    expect(fetchMock).toHaveBeenCalledOnce();
    const [url, init] = fetchMock.mock.calls[0] as unknown as [string, RequestInit];
    expect(url).toBe("/api/records");
    expect(init.method).toBe("POST");
    expect(new Headers(init.headers).get("Content-Type")).toBe("application/json");
    expect(JSON.parse(init.body as string)).toEqual(input);
  });

  it("returns the saved record on 201", async () => {
    stubFetch(json(201, saved));

    expect(await createRecord(input)).toEqual({ ok: true, record: saved });
  });

  it("returns field errors from 400 problem details", async () => {
    const errors = {
      artist: ["Artist is required."],
      year: ["Year must be between 1948 and 2027."],
    };
    stubFetch(json(400, { status: 400, errors }, "application/problem+json"));

    expect(await createRecord(input)).toEqual({ ok: false, errors });
  });

  it("returns a general error for a 400 without field errors", async () => {
    stubFetch(json(400, { status: 400 }, "application/problem+json"));

    const result = await createRecord(input);

    expect(result).toEqual({ ok: false, error: expect.any(String) });
  });

  it.each([500, 502, 503])("returns a user-facing error on %i", async (status) => {
    stubFetch(new Response("<html>Bad Gateway</html>", { status }));

    expect(await createRecord(input)).toEqual({
      ok: false,
      error: "The record could not be saved. Please try again.",
    });
  });

  it("returns a user-facing error when a 201 body is not JSON", async () => {
    stubFetch(new Response("<html>proxy page</html>", { status: 201 }));

    expect(await createRecord(input)).toEqual({
      ok: false,
      error: "The record could not be saved. Please try again.",
    });
  });

  it("returns a general error when a 400 body is not JSON", async () => {
    stubFetch(new Response("Bad Request", { status: 400 }));

    expect(await createRecord(input)).toEqual({ ok: false, error: expect.any(String) });
  });

  it("returns a user-facing error when the network fails", async () => {
    stubFetch(new TypeError("Failed to fetch"));

    expect(await createRecord(input)).toEqual({
      ok: false,
      error: "The record could not be saved. Please try again.",
    });
  });
});

describe("listRecords", () => {
  afterEach(() => vi.unstubAllGlobals());

  const loadFailed = "Your collection could not be loaded. Please reload the page.";

  it("GETs /api/records and returns the records in the order given", async () => {
    const older: RecordResponse = { ...saved, id: "019a8f3d-0000-7000-8000-000000000001" };
    const fetchMock = stubFetch(json(200, [saved, older]));

    const records = await listRecords();

    expect(records).toEqual([saved, older]);
    const [url, init] = fetchMock.mock.calls[0] as unknown as [string, RequestInit | undefined];
    expect(url).toBe("/api/records");
    expect(init?.method ?? "GET").toBe("GET");
  });

  it("returns an empty array for an empty collection", async () => {
    stubFetch(json(200, []));

    expect(await listRecords()).toEqual([]);
  });

  it.each([500, 503, 404])("throws a user-facing error on %i", async (status) => {
    stubFetch(json(status, { status }, "application/problem+json"));

    await expect(listRecords()).rejects.toThrow(loadFailed);
  });

  it("throws a user-facing error when the network fails", async () => {
    stubFetch(new TypeError("Failed to fetch"));

    await expect(listRecords()).rejects.toThrow(loadFailed);
  });

  it("throws a user-facing error when a 200 body is not JSON", async () => {
    stubFetch(new Response("<html>proxy page</html>", { status: 200 }));

    await expect(listRecords()).rejects.toThrow(loadFailed);
  });
});
