import type { JSX } from "@solidjs/web";
import { render } from "@solidjs/web";
import { flush } from "solid-js";

export interface Rendered {
  /** The element the component was mounted into (attached to document.body). */
  container: HTMLElement;
  /** Unmounts the component and removes the container. */
  dispose: () => void;
}

/** Mounts `code` into a fresh container (research.md R9). Call `dispose` when the test ends. */
export function renderInto(code: () => JSX.Element): Rendered {
  const container = document.createElement("div");
  document.body.append(container);
  const unmount = render(code, container);
  return {
    container,
    dispose: () => {
      unmount();
      container.remove();
    },
  };
}

/**
 * Lets pending work finish: applies queued updates, then waits for promises (e.g. a stubbed
 * fetch) and the updates they cause. Solid 2.0 applies writes on the next microtask or `flush()`.
 */
export async function settle(rounds = 3): Promise<void> {
  for (let i = 0; i < rounds; i++) {
    flush();
    await new Promise((resolve) => setTimeout(resolve, 0));
  }
  flush();
}
