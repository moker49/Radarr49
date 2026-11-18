# Multi-version behavior contract

Revision 1 — November 17, 2026.

This is the shared target behavior for the media-manager forks. It describes
requirements, not a claim that either application implements every requirement.
Application-specific status, code locations, migration numbers and test evidence
belong in that application's parity plan and testing guide.

Keep this file byte-for-byte identical in both repositories. Update both copies
when changing the contract. Preserve requirement IDs when refining wording; add
new IDs for new requirements. A completed coding slice must identify its covered
IDs, remaining limits, validation and commit in the application's parity plan.

## Terms and invariants

- **Title**: the library owner (a movie or a series).
- **Unit**: independently searchable content (a movie or an episode).
- **Version**: a persistent title assignment to an ordered child-profile definition.
- **Slot**: one unit/version pair. Monitoring, queue coverage and file ownership
  must never be inferred from a different slot's file.
- **Coverage**: the exact units represented by a release, reservation or file.
- **Primary** supplies legacy singular summaries. **Priority** orders acquisition;
  it does not require the first download to complete before dispatching the next.
- An ordinary profile remains one implicit version. Existing ordinary data must
  work without forced migration into explicit version assignments.
- Labels such as SDR/HDR are examples, not hard-coded behavior.

## Foundation requirements

| ID | Required behavior |
| --- | --- |
| F01 | A composite contains exactly two distinct ordinary child profiles, stable definition IDs, filename-safe unique labels, priority 0/1 and one primary. Reject nested/self references and incomplete or conflicting assignments. Reordering preserves identity. |
| F02 | Child profiles own size overrides with global fallback. Omitted legacy fields preserve saved settings; explicit reset restores global behavior. Release rejection and preferred-size ranking use the same resolver. |
| F03 | New composite titles and their assignments commit atomically, including mixed bulk/import-list additions. Existing-title conversion requires an explicit preview/selection for ambiguous files and revalidates stale snapshots before any writes. Folder moves and conversion are distinct mutations. |
| F04 | Profile changes preserve files and recorded child identity. Composite-to-ordinary conversion retains the selected/matching copy and records other copies as unmanaged. Rescans cannot silently adopt, rename, overwrite or delete unmanaged files. Returning to composite can reclaim only unambiguous retained ownership; retain stable assignment IDs where possible. Child replacement or disabling an assigned composite requires explicit conversion. |
| F05 | Central mutation protection covers services as well as APIs. Legacy destructive/edit requests cannot bypass ownership checks; mixed bulk requests preflight before mutation. Active reservations and file operations block conflicting conversion, deletion and rename. Referenced profiles/definitions cannot be deleted. |
| F06 | Search, RSS, pending/delay processing, release caches, queue comparisons and history carry isolated version/profile/file contexts. Standard automatic searches expand composites into both versions in priority order; explicit version requests target only that version. Missing copies take precedence over upgrades; an unavailable/delayed earlier version does not block an eligible later version. |
| F07 | Each slot has one active acquisition; distinct versions may download concurrently. Reserve all covered slots atomically. Persist intent and dispatch marker before client submission, then bind the returned client/download identity. Definite pre-submission failures release slots; ambiguous submissions retain them without time expiry. Duplicate release identities and ambiguous client jobs cannot create conflicting ownership. |
| F08 | Tracking and manual import preserve exact title, version, coverage, reservation, client and download identity. Explicit reconciliation verifies client job/release/coverage before binding. Manual import of an unrelated source cannot bypass an active reservation or discard a managed download identity. Never guess a child from a legacy primary file. |
| F09 | A physical file may cover multiple units of one version. Ownership, import grouping, duplicate suppression and primary summaries commit consistently for the complete covered set. A release/file cannot claim unrelated units or another version's slots. Partial packs retain explicit imported and outstanding coverage. |
| F10 | Version-aware naming keeps sibling copies distinct and applies consistently to import and rename. Replacement touches only the selected version's file. Revalidate paths, file ownership and source identity before physical changes; unrelated destinations and unmanaged retained files are never overwritten. |
| F11 | Managed imports, replacements, sidecars, cleanup, audit and completion use durable checkpoints. Registration/assignments commit atomically. Record history before dispatching events; replay does not duplicate durable audit rows. Metadata generation runs after completion and cannot make a successful import recopy files. External effects are not promised exactly once. |
| F12 | Startup recovery attempts pending operations from persisted checkpoints, isolates failures and preserves diagnostics/gates. Inspection/resume/cancel validate current checkpoints and identity. No force-complete bypass. Existing files at an ambiguous physical-action checkpoint require verified recovery; cancellation is allowed only where ownership and publication state make it safe. |
| F13 | Scans preserve registered version ownership, refresh existing files in their child context and do not silently adopt unassigned files. Sidecars/extras belong to the correct version. Cleanup removes only captured verified files, protects installed/library/other-job paths and preserves changed or uncaptured contents. Managed imports do not recursively remove an entire source directory. |
| F14 | Explicit version deletion and whole-title deletion respect active operations, retained files and recovery state. Deleting a shared physical file updates all its covered slots consistently. Upgrade/metadata refresh preserves monitoring; manual/missing-file unmonitor policy affects only the intended version/coverage. Retired operations cannot restart after whole-title deletion. Download-client source deletion remains a separate action. |
| F15 | Version status, Missing and Cutoff Unmet evaluate each slot independently, including missing secondary copies behind a populated primary. Queue/reservations exclude already covered slots. Wanted monitoring filters remain explicit. Partial-completion status must not claim a title is complete because one sibling exists. |
| F16 | Complete a download only when its own reserved coverage is durably imported and verified. Honor current completed-download removal and seeding/removability settings. Recheck ownership, fingerprints and path overlap before cleanup. Failed cleanup can retry without repeating import/history. Ordinary behavior remains compatible. |

## Import refinements

| ID | Required behavior |
| --- | --- |
| I01 | Use independent serial copy and verification workers. Copying the next item may overlap verification of the previous one. Neither worker blocks normal client polling. Deduplicate queued/running work and serialize conflicting operations; recovery cannot run the same import concurrently. Shutdown retains recoverable checkpoints. |
| I02 | Copy to private staging and publish at the final path before the final independent destination integrity read. Publication alone is not registration or success: hold final ownership/completion and client cleanup until verification succeeds. Protect scans, renames and other writers during this interval. |
| I03 | Compute SHA-256 while copying and flush writes. Detect source size/write-time changes and incomplete copies. Reuse evidence only for unchanged files within a bounded verification scope; independently hash the destination. Persist evidence needed across checkpoints, never an indefinitely trusted checksum cache. |
| I04 | Revalidate the actual imported file against the selected child profile: allowed quality, applicable minimum format score, language policy and resolved size limits. Unknown identity/language must remain distinguishable from a positively identified mismatch. Apply the application's runtime and multi-unit size semantics rather than copying a movie-only runtime constant. |
| I05 | Import size tolerance is 10%: accept actual size at or above 90% of the resolved minimum and at or below 110% of the resolved maximum. Disabled/unbounded limits remain unbounded. This does not relax release-search size limits or preferred-size ranking. |
| I06 | Classify completed-release content failures explicitly: nonempty download with no supported video, unsupported extension, known wrong language, or size outside the tolerant limits. Archives awaiting extraction and empty/inaccessible paths are not the no-video failure. Exclude sample-only results; automatically fail a group only if every relevant outstanding result is rejected solely for eligible content reasons. |
| I07 | Eligible content failures may fail/blocklist the release and trigger replacement through Failed Download Handling. Scope blocklisting and search to the affected version and outstanding coverage. Honor automatic-redownload and interactive-origin settings, user skip-redownload and client failed-removal settings. Preserve sibling versions and already imported units. |
| I08 | Do not classify access/storage problems, unresolved identity, unknown language, unfinished journal operations or mixed/ambiguous results as automatically replaceable bad releases. Retain recoverable files and clear diagnostics. Existing dangerous/executable-content policies retain their own configured behavior. |
| I09 | Explicit searches ignore monitoring throughout initial evaluation, final dispatch and pending retries. Import and recovery of acquired downloads do not stop because monitoring changed. Failure-replacement searches preserve their origin/identity and bypass monitoring/availability eligibility gates. RSS/push and candidate selection for Wanted still obey their applicable monitoring rules. |
| I10 | Destination checksum mismatch has a separate, bounded local re-copy policy: quarantine the failed publication, restore a prior file where applicable, freshly verify the retained source against its recorded size/hash, then retry the copy once for that client/download/version. Persist enough history to enforce the bound after restart. A changed source, exhausted retry or other verification error requires inspection; it is not an automatic new-release search. |
| I11 | Activity distinguishes waiting to import/copy, importing, waiting to verify, verifying, verification failure and inspection-required errors. Publish state updates when background stages change. Preserve the underlying failure and operation identity instead of replacing it with a generic assignment warning. |
| I12 | Advanced import settings explain the automatic content-failure rules, 10% tolerance, version-specific blocklisting/replacement and governing Failed Download Handling settings. Clarify that these rules are informational, not editable switches, and that operational/unfinished imports require attention. Search reporting distinguishes zero returned releases from returned releases rejected by policy. |
| I13 | Submit releases selected by automatic failed-download replacement to Usenet clients at High priority when per-job priority is supported. Preserve retry origin through pending-release reprocessing. Ordinary grabs use the configured priorities. Local re-copies follow I10. |

## Coverage rules for episode-oriented applications

These refine the shared requirements; they are not permission to discard partial
success or to apply a whole-title failure to every episode.

1. A season pack can yield several files, each with its own coverage. A shared
   multi-episode file is one physical transfer with multiple slot assignments.
2. Validate and register the complete covered set atomically. Reject duplicate,
   changed or outside-reservation coverage before mutation.
3. A failed pack can leave some units imported. Retain those imports and their
   audit history; replacements target only unresolved eligible units of that
   version. Do not recycle a shared file still owning successfully imported slots.
4. Scope bad-release evidence to the failed release/version/coverage. Do not
   prevent an unrelated good release from filling remaining episodes or reject
   the same release for a sibling version without evidence against that version.
5. Final download completion needs every reserved unit accounted for. An imported
   primary, one successful pack file, or matching unrelated history is insufficient.
6. Unknown pack coverage, inconsistent ownership or an active file operation stops
   automatic rejection/replacement and exposes an inspection reason.

## Acceptance scenarios

Every implementation slice must select the relevant scenarios and record actual
results. Passing ordinary-path tests is not evidence for a managed version path.

| ID | Required evidence |
| --- | --- |
| A01 | Ordinary titles continue to search/import/scan normally; legacy and mixed-bulk guards fail before partial writes. |
| A02 | Standard API automatic search of one unmonitored unit selects both versions in priority order; explicit targeting selects one. Repeat searches do not duplicate jobs. RSS remains monitoring-sensitive. |
| A03 | Missing secondary, per-version queue occupancy, two concurrent versions, ambiguous submission and verified reconnection preserve exact identities. |
| A04 | First import and replacement preserve sibling ownership. Include single-unit, shared-file and multi-file pack coverage where applicable. |
| A05 | A slow verification does not prevent the next copy or client polling; duplicate workers and simultaneous recovery cannot mutate the same operation. |
| A06 | Interrupt/restart at staging, publication, verification, registration, cleanup and event checkpoints. Assert file bytes, ownership, gates and nonduplicated audit records. |
| A07 | Test exact size-tolerance boundaries, wrong versus unknown language, unsupported/no-video contents, archives, sample-only results, storage failures and mixed result sets. |
| A08 | Eligible rejection fails/blocklists only the affected version/coverage; replacement survives unmonitoring. Test disabled retry, interactive-origin restriction and user skip settings. |
| A09 | Corrupt a published copy: verify quarantine/rollback, one verified-source re-copy and exhaustion after another mismatch/restart. Changed or missing source prevents automatic retry. |
| A10 | Partial pack success followed by failed remaining contents preserves installed files/history and searches only outstanding units of that version. |
| A11 | Cleanup respects removal/seeding settings, unavailable clients, retained/changed files, shared paths and metadata failures. |
| A12 | UI/API report background stages, specific rejection/recovery reasons and zero-results versus policy rejection accurately. Documentation matches implemented behavior. |
| A13 | Check the client submission priority for ordinary Usenet grabs and automatic failure replacements, including a replacement that passes through the pending queue. |

Use isolated databases, generated media and local client/indexer test doubles for
destructive and failure-injection scenarios. External-client, platform, database
and deployment validation must be reported separately; a local fixture is not
evidence that all those environments passed.
