import {
  describe,
  expect,
  it,
} from "vitest"

import {
  createAssessmentWorkspaceRouteState,
} from "./assessmentWorkspaceRouteState"

import {
  createAssessmentWorkspaceHeaderContext,
} from "./assessmentWorkspaceHeaderModel"


describe(
  "assessment workspace route state",
  () => {

    it(
      "creates workspace route context",
      () => {
        const result =
          createAssessmentWorkspaceRouteState(
            "assessment-1",
            "org-1",
            "requirements",
          )

        expect(result.section)
          .toBe("requirements")
      },
    )

  },
)


describe(
  "assessment workspace header model",
  () => {

    it(
      "creates header context",
      () => {
        const result =
          createAssessmentWorkspaceHeaderContext(
            "overview",
          )

        expect(result.status)
          .toBe("Preparation")
      },
    )

  },
)
