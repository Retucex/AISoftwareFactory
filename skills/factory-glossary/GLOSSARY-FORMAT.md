# Glossary format

Each entry:

```md
**Order**:
A customer's request for goods, from placement to delivery.
_Avoid_: purchase, transaction
```

- **Be opinionated.** Where several words exist for one concept, pick the best and list the others under `_Avoid_`.
- **Keep it tight.** One or two sentences saying what the thing is, not what it does.
- **Only this context's terms.** General programming concepts (timeouts, error types, utility patterns) stay out, however much the project uses them.
- **Group under subheadings** when clusters emerge; a flat list is fine until then.
- **Create the file with its first term**, with a title and one or two sentences on what the context is. `factory register` has usually created it: replace its `_None yet._` line.

## Several contexts

`GLOSSARY-MAP.md` at the repo root lists each context, where its glossary is, and how the contexts relate:

```md
# Glossary Map

## Contexts

- [Ordering](./src/ordering/GLOSSARY.md): receives and tracks customer orders
- [Billing](./src/billing/GLOSSARY.md): generates invoices and processes payments

## Relationships

- **Ordering → Billing**: Ordering emits `OrderPlaced`; Billing consumes it to invoice
```
