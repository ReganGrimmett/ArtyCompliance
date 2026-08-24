import {
  describe,
  expect,
  it,
} from "vitest"

import {
  createAssessmentSearchState,
} from "./assessmentSearchModel"

import {
  resolveAssessmentRisk,
} from "./assessmentRiskModel"


describe(
  "assessment management experience",
  () => {

    it(
      "creates assessment search state",
      () => {

        const result =
          createAssessmentSearchState(
            "cmmc",
          )

        expect(
          result.query,
        )
          .toBe(
            "cmmc",
          )

      },
    )


    it(
      "resolves assessment risk",
      () => {

        const result =
          resolveAssessmentRisk(
            {
              assessmentId:"1",
              level:"High",
              reasons:[
                "Evidence missing",
              ],
            },
          )

        expect(
          result.level,
        )
          .toBe(
            "High",
          )

      },
    )

  },
)
