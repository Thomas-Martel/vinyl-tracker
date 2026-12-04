import { afterEach, describe, expect, it, vi } from "vitest";
import { App } from "./App";
import { control, fill, submit } from "./test/form";
import { type Rendered, renderInto } from "./test/render";

type Handler = (init: RequestInit) => Response;

/** Stubs fetch: GET /api/records returns [], POST /api/records answers with `onPost`. */
function stubApi(onPost: Handler) {
  const fetchMock = vi.fn(async (url: string, init: RequestInit = {}) => {
    if (url === "/api/records" && (init.method ?? "GET") === "GET") return Response.json([]);
    if (url === "/api/records" && init.method === "POST") return onPost(init);
    return new Response(null, { status: 404 });
  });
  vi.stubGlobal("fetch", fetchMock);
  return fetchMock;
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
