// Text helpers for note titles and URLs.

/** "Hello, World!" -> "hello-world": lowercase words joined by single dashes. */
export function slugify(text) {
  return text
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

/** "the quick fox" -> "The Quick Fox". */
export function titleCase(text) {
  return text.replace(/\b([a-z])/g, (m) => m.toUpperCase());
}
