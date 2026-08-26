import {
  describe,
  expect,
  it,
} from "vitest"

import {
  buildEvidenceInventoryQuery,
} from "./evidenceWorkspace"


describe(
  "buildEvidenceInventoryQuery",
  ()=>{
    it(
      "builds governed evidence inventory parameters",
      ()=>{
        const query=
          buildEvidenceInventoryQuery({
            search:" system security plan ",
            status:"Approved",
            freshness:"stale",
            includeArchived:true,
            sortBy:"expires",
            sortDirection:"asc",
            page:2,
            pageSize:200,
          })

        const params=
          new URLSearchParams(
            query,
          )

        expect(
          params.get("search"),
        ).toBe(
          "system security plan",
        )

        expect(
          params.get("status"),
        ).toBe(
          "Approved",
        )

        expect(
          params.get("freshness"),
        ).toBe(
          "stale",
        )

        expect(
          params.get("includeArchived"),
        ).toBe(
          "true",
        )

        expect(
          params.get("sortBy"),
        ).toBe(
          "expires",
        )

        expect(
          params.get("sortDirection"),
        ).toBe(
          "asc",
        )

        expect(
          params.get("page"),
        ).toBe(
          "2",
        )

        expect(
          params.get("pageSize"),
        ).toBe(
          "200",
        )
      },
    )
  },
)