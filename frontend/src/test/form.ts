import { settle } from "./render";

type Control = HTMLInputElement | HTMLTextAreaElement;

/** The form control submitted under `name`. */
export function control(form: HTMLFormElement, name: string): Control {
  const element = form.elements.namedItem(name);
  if (!(element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement)) {
    throw new Error(`No input or textarea named "${name}".`);
  }
  return element;
}

/** Types `value` into the control named `name`, as a user would. */
export async function fill(form: HTMLFormElement, name: string, value: string): Promise<void> {
  const element = control(form, name);
  element.value = value;
  element.dispatchEvent(new InputEvent("input", { bubbles: true }));
  await settle();
}

/** The labelled control for a visible label text, e.g. "Catalog number". */
export function labelled(container: HTMLElement, text: string): HTMLElement {
  const label = [...container.querySelectorAll("label")].find(
    (l) => l.textContent?.trim() === text,
  );
  if (!label) throw new Error(`No label "${text}".`);
  const target = label.htmlFor ? document.getElementById(label.htmlFor) : null;
  if (!target) throw new Error(`Label "${text}" names no control.`);
  return target;
}

/** Opens the Format select and returns its option texts. */
export async function formatOptions(container: HTMLElement): Promise<string[]> {
  labelled(container, "Format").click();
  await settle();
  return [...document.querySelectorAll('[role="option"]')].map((o) => o.textContent?.trim() ?? "");
}

/** Chooses `text` in the Format select. */
export async function chooseFormat(container: HTMLElement, text: string): Promise<void> {
  await formatOptions(container);
  const option = [...document.querySelectorAll<HTMLElement>('[role="option"]')].find(
    (o) => o.textContent?.trim() === text,
  );
  if (!option) throw new Error(`No format option "${text}".`);
  option.click();
  await settle();
}

/** Clicks the form's submit button and lets the result settle. */
export async function submit(form: HTMLFormElement): Promise<void> {
  const button = form.querySelector<HTMLButtonElement>('button[type="submit"]');
  if (!button) throw new Error("No submit button.");
  button.click();
  await settle();
}
