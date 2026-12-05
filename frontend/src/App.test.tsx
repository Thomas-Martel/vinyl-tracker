import { afterEach, describe, expect, it, vi } from "vitest";
import { App } from "./App";
import type { RecordResponse } from "./api/types";
import { control, fill, submit } from "./test/form";
import { type Rendered, renderInto, settle } from "./test/render";

type Handler = (init: RequestInit) => Response;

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

/**
 * Stubs fetch: GET /api/records answers with `list()` (default: an empty collection),
 * POST /api/records answers with `onPost`.
 */
function stubApi(onPost: Handler, list: () => Response = () => Response.json([])) {
  const fetchMock = vi.fn(async (url: string, init: RequestInit = {}) => {
    if (url === "/api/records" && (init.method ?? "GET") === "GET") return list();
    if (url === "/api/records" && init.method === "POST") return onPost(init);
    return new Response(null, { status: 404 });
  });
  vi.stubGlobal("fetch", fetchMock);
  return fetchMock;
}

const noPost: Handler = () => new Response(null, { status: 500 });

/** Artist and title of each listed row, top to bottom. */
function listedTitles(container: HTMLElement): string[] {
  return [...container.querySelectorAll(".collection tbody tr")].map((row) => {
    const [artist, title] = [...row.querySelectorAll("td")].map((cell) => cell.textContent);
    return `${artist} / ${title}`;
  });
}

function problem(status: number, body: object) {
  return new Response(JSON.stringify({ status, ...body }), {
    status,
    headers: { "Content-Type": "application/problem+json" },
  });
}

describe("App", () => {
  let rendered: Rendered | undefined;
  afterEach(() => {
    rendered?.dispose();
    rendered = undefined;
    vi.unstubAllGlobals();
  });

  function renderApp() {
    rendered = renderInto(() => <App />);
    const form = rendered.container.querySelector("form");
    if (!form) throw new Error("No form rendered.");
    return { container: rendered.container, form };
  }

  describe("collection", () => {
    it("loads the collection on open and lists it in the order returned", async () => {
      const fetchMock = stubApi(noPost, () => Response.json([kindOfBlue, debut]));
      const { container } = renderApp();

      await settle();

      expect(fetchMock).toHaveBeenCalledWith("/api/records");
      expect(listedTitles(container)).toEqual(["Miles Davis / Kind of Blue", "Björk / Debut"]);
    });

    it("shows a loading message until the collection arrives", async () => {
      let respond: (response: Response) => void = () => {};
      const pending = new Promise<Response>((resolve) => {
        respond = resolve;
      });
      vi.stubGlobal(
        "fetch",
        vi.fn(() => pending),
      );
      const { container } = renderApp();
      await settle();

      expect(container.querySelector(".collection-loading")?.textContent).toBe(
        "Loading collection…",
      );
      expect(container.querySelector(".collection")).toBeNull();

      respond(Response.json([kindOfBlue]));
      await settle();

      expect(container.querySelector(".collection-loading")).toBeNull();
      expect(listedTitles(container)).toEqual(["Miles Davis / Kind of Blue"]);
    });

    it("shows the empty state for an empty collection", async () => {
      stubApi(noPost);
      const { container } = renderApp();

      await settle();

      expect(container.textContent).toContain("Your collection is empty");
    });

    it("shows a message when the collection cannot be loaded, and still offers the form", async () => {
      stubApi(noPost, () => new Response(null, { status: 500 }));
      const { container, form } = renderApp();

      await settle();

      expect(container.querySelector(".collection-error")?.textContent).toContain(
        "Your collection could not be loaded. Please reload the page.",
      );
      expect(form.isConnected).toBe(true);
    });
  });

  it("lists a newly added record first, without reloading the page", async () => {
    const stored: RecordResponse[] = [debut];
    const fetchMock = stubApi(
      (init) => {
        const record: RecordResponse = {
          ...debut,
          ...JSON.parse(init.body as string),
          id: "019a8f3e-ffff-7000-8000-000000000002",
          addedAt: "2026-12-03T14:05:12.345Z",
        };
        stored.unshift(record);
        return Response.json(record, { status: 201 });
      },
      () => Response.json([...stored]),
    );
    const { container, form } = renderApp();
    await settle();
    expect(listedTitles(container)).toEqual(["Björk / Debut"]);

    await fill(form, "artist", "Miles Davis");
    await fill(form, "title", "Kind of Blue");
    await submit(form);
    await settle();

    expect(listedTitles(container)).toEqual(["Miles Davis / Kind of Blue", "Björk / Debut"]);
    const gets = fetchMock.mock.calls.filter(([, init]) => (init?.method ?? "GET") === "GET");
    expect(gets).toHaveLength(2);
  });

  it("shows every invalid field, including a year that is not a whole number (FR-007)", async () => {
    const fetchMock = stubApi(() =>
      problem(400, {
        errors: {
          artist: ["Artist is required."],
          year: ["Year must be between 1948 and 2027."],
        },
      }),
    );
    const { form } = renderApp();

    await fill(form, "artist", "   ");
    await fill(form, "title", "Kind of Blue");
    await fill(form, "year", "late 60s");
    await submit(form);

    const post = fetchMock.mock.calls.find(([, init]) => init?.method === "POST");
    expect(JSON.parse(post?.[1]?.body as string)).toMatchObject({
      artist: "   ",
      year: "late 60s",
    });
    for (const [name, message] of [
      ["artist", "Artist is required."],
      ["year", "Year must be between 1948 and 2027."],
    ]) {
      const field = control(form, name as string).closest('[data-slot="field"]');
      expect(field?.querySelector('[data-slot="field-error"]')?.textContent?.trim()).toBe(message);
    }
  });

  it.each([
    ["a 400", () => problem(400, { errors: { artist: ["Artist is required."] } })],
    ["a 500", () => problem(500, { title: "An error occurred while processing your request." })],
  ])("does not reload the collection after %s", async (_, answer) => {
    const fetchMock = stubApi(answer, () => Response.json([debut]));
    const { form } = renderApp();
    await settle();

    await fill(form, "artist", "  ");
    await fill(form, "title", "Kind of Blue");
    await submit(form);
    await settle();

    const gets = fetchMock.mock.calls.filter(([, init]) => (init?.method ?? "GET") === "GET");
    expect(gets).toHaveLength(1);
  });

  it("renders the add form", () => {
    stubApi(() => new Response(null, { status: 500 }));

    const { form } = renderApp();

    expect(control(form, "artist")).toBeTruthy();
    expect(form.querySelector('button[type="submit"]')?.textContent?.trim()).toBe("Add record");
  });

  it("POSTs the typed values as JSON and confirms the save", async () => {
    const fetchMock = stubApi((init) =>
      Response.json(
        {
          id: "019a8f3e-6c1d-7b2a-9f00-3c4d5e6f7a8b",
          ...JSON.parse(init.body as string),
          addedAt: "2026-12-03T14:05:12.345Z",
        },
        { status: 201 },
      ),
    );
    const { container, form } = renderApp();

    await fill(form, "artist", "Miles Davis");
    await fill(form, "title", "Kind of Blue");
    await fill(form, "year", "1959");
    await submit(form);

    const post = fetchMock.mock.calls.find(([, init]) => init?.method === "POST");
    expect(post).toBeDefined();
    expect(new Headers(post?.[1]?.headers).get("Content-Type")).toBe("application/json");
    expect(JSON.parse(post?.[1]?.body as string)).toEqual({
      artist: "Miles Davis",
      title: "Kind of Blue",
      year: 1959,
      format: null,
      country: null,
      catalogNumber: null,
      note: null,
    });
    expect(container.querySelector('[role="status"]')?.textContent?.trim()).toBe(
      "Saved Kind of Blue",
    );
  });

  it("shows the server's field error on a 400", async () => {
    stubApi(() => problem(400, { errors: { artist: ["Artist is required."] } }));
    const { form } = renderApp();

    await fill(form, "artist", "  ");
    await fill(form, "title", "Kind of Blue");
    await submit(form);

    const field = control(form, "artist").closest('[data-slot="field"]');
    expect(field?.querySelector('[data-slot="field-error"]')?.textContent?.trim()).toBe(
      "Artist is required.",
    );
    expect(control(form, "title").value).toBe("Kind of Blue");
  });
});
