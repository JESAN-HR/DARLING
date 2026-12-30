# Offline relationship report

Use Lists to compare two small JSON snapshots. Paste a complete following document in the first box and a complete followers document in the second. Enter the expected owner's login and numeric ID separately. Use data you are allowed to read. No login, API key or network access is needed.

Example format for a synthetic pair. Replace both sample timestamps with the same actual acquisition time in UTC. Stale examples are intentionally rejected.

```json
{"Owner":{"Id":9000,"Login":"exampleowner"},"Kind":"following","At":"2026-12-30T10:00:00Z","Total":1,"PageCount":1,"Complete":true,"Pages":[{"Number":1,"Status":200,"Users":[{"Id":42,"Login":"exampleuser"}]}]}
```

```json
{"Owner":{"Id":9000,"Login":"exampleowner"},"Kind":"followers","At":"2026-12-30T10:00:00Z","Total":0,"PageCount":1,"Complete":true,"Pages":[{"Number":1,"Status":200,"Users":[]}]}
```

Use exact property names, 1–100 contiguous pages, at most 100 users per page, a distinct account total and at most one million characters per document. Include one successful empty page for an empty set. Acquisition time must be within the past day. Different times, missing pages, non-200 status, inconsistent IDs and incomplete snapshots invalidate the report.

Matching final membership keeps mutual relationships. A reset would first remove those relationships too. DARLING only compares declared snapshots. It cannot authenticate imports, detect dishonesty in the metadata or check for subsequent changes. Filter by login to narrow long sections. Profile addresses are plain text for manual use. Clear lists after reading.
