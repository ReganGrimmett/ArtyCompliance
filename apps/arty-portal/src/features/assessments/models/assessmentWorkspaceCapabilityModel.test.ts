import {
  describe,
  expect,
  it,
} from "vitest"

import {
  isAssessmentWorkspaceCapabilityAvailable,
  resolveAssessmentWorkspaceCapability,
} from "./assessmentWorkspaceCapabilityModel"


describe(
  "assessmentWorkspaceCapabilityModel",
  () => {

    it(
      "allows visible sections",
      () => {

        expect(
          isAssessmentWorkspaceCapabilityAvailable(
            {
              section: "overview",
              canView: true,
            },
          ),
        )
          .toBe(true)

      },
    )


    it(
      "blocks hidden sections",
      () => {

        expect(
          isAssessmentWorkspaceCapabilityAvailable(
            {
              section: "closure",
              canView: false,
            },
          ),
        )
          .toBe(false)

      },
    )


    it(
      "resolves edit capability",
      () => {

        expect(
          resolveAssessmentWorkspaceCapability(
            {
              section: "documents",
              canView: true,
              canEdit: true,
            },
          )
        )
          .toEqual(
            {
              section: "documents",
              available: true,
              editable: true,
            },
          )

      },
    )

  },
)
