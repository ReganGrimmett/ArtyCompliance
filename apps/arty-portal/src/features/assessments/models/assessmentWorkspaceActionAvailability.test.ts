import {
  describe,
  expect,
  it,
} from "vitest"

import {
  isAssessmentWorkspaceActionAvailable,
} from "./assessmentWorkspaceActionAvailability"


describe(
  "assessmentWorkspaceActionAvailability",
  () => {

    it(
      "allows valid preparation editing",
      () => {

        expect(
          isAssessmentWorkspaceActionAvailable(
            {
              section: "documents",
              action: "edit",
              canViewWorkspace: true,
              canEditWorkspace: true,
              status: "preparation",
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks closure outside closure lifecycle",
      () => {

        expect(
          isAssessmentWorkspaceActionAvailable(
            {
              section: "closure",
              action: "close",
              canViewWorkspace: true,
              canCloseWorkspace: true,
              status: "execution",
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "blocks edits without workspace permission",
      () => {

        expect(
          isAssessmentWorkspaceActionAvailable(
            {
              section: "documents",
              action: "edit",
              canViewWorkspace: true,
              canEditWorkspace: false,
              status: "preparation",
            },
          ),
        )
          .toBe(false)

      },
    )

  },
)
