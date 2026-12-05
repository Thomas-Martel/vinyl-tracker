import { createMemo, createSignal } from "solid-js";
import { afterEach, describe, expect, it } from "vitest";
import { type Rendered, renderInto, settle } from "./render";

// Proves the test harness itself: Solid 2.0 renders in jsdom, reacts to events and async work.
describe("renderInto", () => {
  let rendered: Rendered | undefined;
  afterEach(() => rendered?.dispose());

  it("renders a component and reacts to a click", async () => {
    function Counter() {
      const [count, setCount] = createSignal(0);
      return (
        <button type="button" onClick={() => setCount((c) => c + 1)}>
          Clicked {count()}
        </button>
      );
    }
    rendered = renderInto(() => <Counter />);
    const button = rendered.container.querySelector("button");

    button?.click();
    await settle();

    expect(button?.textContent).toBe("Clicked 1");
  });

  it("shows the result of an async computation once settled", async () => {
    function Greeting() {
      const name = createMemo(() => Promise.resolve("Miles"));
      return <p>Hello {name()}</p>;
    }
    rendered = renderInto(() => <Greeting />);

    await settle();

    expect(rendered.container.textContent).toBe("Hello Miles");
  });

  it("removes the container on dispose", () => {
    rendered = renderInto(() => <p>temporary</p>);
    const { container } = rendered;

    rendered.dispose();
    rendered = undefined;

    expect(container.isConnected).toBe(false);
  });
});
