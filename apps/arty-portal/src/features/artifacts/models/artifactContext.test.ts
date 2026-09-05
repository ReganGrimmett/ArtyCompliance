import { describe, expect, it } from "vitest";
import {
  canDisplayProviderArtifactMetadata,
} from "./artifactContext";

describe("artifact context boundary", () => {
  it("allows provider metadata only in provider context", () => {
    expect(
      canDisplayProviderArtifactMetadata({
        scope: "provider",
        organizationId: "org-1",
        providerId: "provider-1",
      })
    ).toBe(true);
  });

  it("blocks provider metadata in organization context", () => {
    expect(
      canDisplayProviderArtifactMetadata({
        scope: "organization",
        organizationId: "org-1",
      })
    ).toBe(false);
  });
});
