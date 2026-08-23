import {
    describe,
    expect,
    it,
} from "vitest";

import {
    buildAssessmentWorkspaceSummary,
} from "./assessmentWorkspaceModel";

describe(
    "assessment workspace model",
    () => {

        it(
            "creates workspace summary presentation data",
            () => {
                const result =
                    buildAssessmentWorkspaceSummary({
                        name: "CMMC Assessment",
                        framework: "CMMC",
                        level: 2,
                        status: "Scheduled",
                        progress: 35,
                        assessmentDate: "2026-09-01",
                    });

                expect(result.title)
                    .toBe("CMMC Assessment");

                expect(result.subtitle)
                    .toBe("CMMC / Level 2");

                expect(result.progress)
                    .toBe(35);
            },
        );

        it(
            "normalizes invalid progress values",
            () => {
                const result =
                    buildAssessmentWorkspaceSummary({
                        name: "Assessment",
                        progress: 500,
                    });

                expect(result.progress)
                    .toBe(100);
            },
        );

        it(
            "provides safe defaults",
            () => {
                const result =
                    buildAssessmentWorkspaceSummary({
                        name: "Assessment",
                    });

                expect(result.status)
                    .toBe("Unknown");

                expect(result.dateLabel)
                    .toBe("Not scheduled");
            },
        );
    },
);
