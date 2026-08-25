import {
    describe,
    expect,
    it,
} from "vitest";

import {
    filterAssessments,
    sortAssessments,
} from "./assessmentListModel";

import type {
    AssessmentSummary,
} from "../../services/api/assessments";

const items = [
    {
        id: "1",
        name: "Alpha",
        framework: "CMMC",
        status: "Scheduled",
        progressPercent: 20,
    },
    {
        id: "2",
        name: "Beta",
        framework: "NIST",
        status: "In Progress",
        progressPercent: 80,
    },
] as AssessmentSummary[];

describe(
    "assessment list model",
    () => {
        it(
            "filters by search",
            () => {
                expect(
                    filterAssessments(
                        items,
                        {
                            search: "beta",
                            status: "",
                        },
                    ),
                ).toHaveLength(1);
            },
        );

        it(
            "filters by status",
            () => {
                expect(
                    filterAssessments(
                        items,
                        {
                            search: "",
                            status: "Scheduled",
                        },
                    ),
                ).toHaveLength(1);
            },
        );

        it(
            "sorts by progress",
            () => {
                expect(
                    sortAssessments(
                        items,
                        "progress",
                    )[0].id,
                ).toBe("2");
            },
        );
    },
);
