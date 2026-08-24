import {
  describe,
  expect,
  it,
} from "vitest"

import {
  resolveAssessmentWorkspaceLifecyclePresentation,
} from "./assessmentWorkspaceLifecyclePresentationModel"


describe(
  "assessmentWorkspaceLifecyclePresentationModel",
  () => {

    it(
      "shows preparation actions",
      () => {

        expect(
          resolveAssessmentWorkspaceLifecyclePresentation(
            "preparation",
          )
            .actions,
        )
          .toEqual(
            [
              "view",
              "edit",
              "submit",
            ],
          )

      },
    )


    it(
      "shows closure action",
      () => {

        expect(
          resolveAssessmentWorkspaceLifecyclePresentation(
            "closure",
          )
            .actions,
        )
          .toContain(
            "close",
          )

      },
    )


  },
)
