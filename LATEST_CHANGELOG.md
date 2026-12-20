## v2.1.4 (patch)

Changes since v2.1.3:

- Drop the unneeded unsafe modifier from two colour tests (IDE0380) (Claude)
- Pass LabelText's value to RenderTextClipped without computing an end pointer (Claude)
- [patch] Draw text longer than 3 KB in every provider text method (Claude)
- Point the backends at their own context for frames and shutdown [patch] (Claude)
- Throw for a missing font file or a size ImGui rejects [patch] (Claude)
- Read the default font without building the atlas [patch] (Claude)
- Load every setting from an INI with non-ASCII names when given its length [patch] (Claude)

