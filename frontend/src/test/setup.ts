// jsdom lacks the Web Animations API; ui-sdk popups call getAnimations() when they open and close.
if (!("getAnimations" in Element.prototype)) {
  Object.defineProperty(Element.prototype, "getAnimations", {
    value: () => [],
    configurable: true,
  });
}
