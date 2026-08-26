import {
  describe,
  expect,
  it,
} from "vitest"

import {
  buildFindingInventoryQuery,
} from "./findingsWorkspace"


describe(
  "buildFindingInventoryQuery",
  ()=>{
    it(
      "builds governed finding inventory parameters",
      ()=>{
        const query=
          buildFindingInventoryQuery({
            search:" access control ",
            status:"Open",
            severity:"High",
            includeArchived:true,
            sortBy:"severity",
            sortDirection:"desc",
            page:3,
            pageSize:100,
          })

        const params=
          new URLSearchParams(
            query,
          )

        expect(
          params.get("search"),
        ).toBe(
          "access control",
        )

        expect(
          params.get("status"),
        ).toBe(
          "Open",
        )

        expect(
          params.get("severity"),
        ).toBe(
          "High",
        )

        expect(
          params.get("includeArchived"),
        ).toBe(
          "true",
        )

        expect(
          params.get("sortBy"),
        ).toBe(
          "severity",
        )

        expect(
          params.get("sortDirection"),
        ).toBe(
          "desc",
        )

        expect(
          params.get("page"),
        ).toBe(
          "3",
        )

        expect(
          params.get("pageSize"),
        ).toBe(
          "100",
        )
      },
    )
  },
)