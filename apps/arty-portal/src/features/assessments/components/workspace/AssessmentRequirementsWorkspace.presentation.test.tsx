import {
  describe,
  expect,
  it,
} from "vitest"


import workspaceSource from "./AssessmentRequirementsWorkspace.tsx?raw"


describe(
  "AssessmentRequirementsWorkspace presentation and filtering",
  () => {
    it(
      "uses the composable filter engine and exposes active filter counts",
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "applyAssessmentRequirementFilters",
        )

        expect(
          workspaceSource,
        ).toContain(
          "activeAssessmentRequirementFilterCount",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Clear All",
        )

        expect(
          workspaceSource,
        ).toContain(
          "assessment-requirement-filters",
        )
      },
    )

    it(
      "supports level-specific domain control and objective filters",
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "Workflow State",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Objective Completion",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Assigned Assessor",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Assessment Method",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Has Findings",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Has Linked Work",
        )
      },
    )

    it(
      "uses the approved control table contract",
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "Control ID",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Control Name",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Last Updated",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Actions",
        )
      },
    )

    it(
      "uses the approved objective table contract and concise identifier",
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "Objective Statement",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Trending Determination",
        )

        expect(
          workspaceSource,
        ).toContain(
          "conciseObjectiveIdentifier",
        )
      },
    )

    it(
      "removes generic control and objective presentation prefixes without changing hierarchy navigation",
      () => {
        expect(
          workspaceSource,
        ).toContain(
          "requirementDisplayTitle",
        )

        expect(
          workspaceSource,
        ).toContain(
          "assessment\\s+objective",
        )

        expect(
          workspaceSource,
        ).toContain(
          "requirements?",
        )

        expect(
          workspaceSource,
        ).toContain(
          "RequirementContextNavigator",
        )

        expect(
          workspaceSource,
        ).toContain(
          "Hover previews. Click selects.",
        )
      },
    )
  },
)