# Release procedure

1. Confirm the authenticated GitHub owner and inspect the repository and latest tags. Preserve existing history. For a new repository, configure topics, the description, Issues, Discussions where supported, and the default branch. Configure Pages when the browser demo exists.
2. Restore with the pinned SDK, build, run tests, and audit dependencies. Create and verify the portable ZIP with `python scripts/package_portable.py`.
3. Perform the milestone desktop, offline, and visual checks on Windows 11. Record actual results, verify the final package checksum, and capture genuine screenshots and GIFs. Update release history, versioned media links, status, and known issues.
4. Commit the milestone including its QA evidence and verify that CI passes. Tag the exact final commit with the milestone version. Publish a GitHub prerelease for alphas, betas, and release candidates. Attach the exact tested archives and SHA-256 checksum file.
5. From `gh release view <tag> --repo alirezabandegi/PawPal` and an unauthenticated download request, check public availability of the release and its assets. Verify the downloaded bytes against the checksum. Continue to the next version after verification.

A Windows CI build validates compilation and packaging. Publication also requires the interactive Windows gate and genuine media. The Foundation workflow creates candidate artifacts and has read-only repository permissions.
