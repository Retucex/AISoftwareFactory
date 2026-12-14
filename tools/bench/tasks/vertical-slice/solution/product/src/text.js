// Text helpers for note titles and URLs.

/** "Hello, World!" -> "hello-world": lowercase words joined by single dashes. */
export function slugify(text) {
  return text
    .toLowerCase()
    .replace(/[^a-z]+/g, "-")
    .replace(/^-+|-+$/g, "");
}

/** "the quick fox" -> "The Quick Fox". */
export function titleCase(text) {
  return text.replace(/\b([a-z])/g, (m) => m.toUpperCase());
}

/** At most `max` characters, cut at a word boundary with "…" (spec text, change add-truncate). */
export function truncate(text, max) {
  if (max < 1) throw new RangeError("max must be at least 1");
  if (text.length <= max) return text;
  let head = text.slice(0, max - 1);
  if (text[max - 1] !== " " && head.includes(" ")) head = head.slice(0, head.lastIndexOf(" "));
  return head.trimEnd() + "…";
}
