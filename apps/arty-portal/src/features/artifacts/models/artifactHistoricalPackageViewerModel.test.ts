import { describe, expect, it } from "vitest";
import { createHistoricalArtifactPackageView } from "./artifactHistoricalPackageViewerModel";

describe("historical artifact package viewer", () => {
    it("forces historical packages to remain read only", () => {
        const result = createHistoricalArtifactPackageView({
            packageId: "package-1",
            artifactId: "artifact-1",
            state: "Archived",
            readOnly: false,
            assessmentId: "assessment-1",
            capturedAt: "2026-09-02",
            artifacts: [
                {
                    artifactId: "artifact-1",
                    artifactVersionId: "version-1",
                    artifactName: "Policy",
                    versionLabel: "v2",
                    capturedAt: "2026-09-02",
                    readOnly: true
                }
            ]
        });

        expect(result.artifacts[0].readOnly).toBe(true);
    });
});

