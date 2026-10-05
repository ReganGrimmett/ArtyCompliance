import {
 describe,
 expect,
 it,
} from "vitest"

import {
 buildOrganizationArtifactLibraryQuery,
} from "./organizationArtifacts"

describe(
 "Organization Artifact inventory query",
 () => {

  it(
   "serializes server sort and pagination",
   () => {

    const query =
     buildOrganizationArtifactLibraryQuery({
      page:3,
      pageSize:25,
      sortField:"lastUpdated",
      sortDirection:"desc",
     })

    expect(query.get("page")).toBe("3")
    expect(query.get("pageSize")).toBe("25")
    expect(query.get("sortField")).toBe("lastUpdated")
    expect(query.get("sortDirection")).toBe("desc")

   },
  )

  it(
   "serializes Show Archived and server filters",
   () => {

    const query =
     buildOrganizationArtifactLibraryQuery({
      includeArchived:true,
      status:"Published",
      framework:"CMMC",
      assessmentUsage:"used",
      updatedWithinDays:30,
     })

    expect(query.get("includeArchived")).toBe("true")
    expect(query.get("status")).toBe("Published")
    expect(query.get("framework")).toBe("CMMC")
    expect(query.get("assessmentUsage")).toBe("used")
    expect(query.get("updatedWithinDays")).toBe("30")

   },
  )

  it(
   "trims text query state",
   () => {

    const query =
     buildOrganizationArtifactLibraryQuery({
      search:"  evidence  ",
      artifactType:"  Diagram  ",
     })

    expect(query.get("search")).toBe("evidence")
    expect(query.get("artifactType")).toBe("Diagram")

   },
  )

  it(
   "omits undefined query state",
   () => {

    expect(
     buildOrganizationArtifactLibraryQuery(
      {},
     ).toString(),
    ).toBe("")

   },
  )

 },
)
it('pins applicability filtering to the supplied Assessment without changing ordinary inventory', () => {
 const assessment = 'd2b6eb26-ed81-49eb-bfc6-7b18e10c43b1'
 const query = buildOrganizationArtifactLibraryQuery({ applicableAssessmentId: assessment, page: 2, pageSize: 25 })
 expect(query.get('applicableAssessmentId')).toBe(assessment)
 expect(query.get('page')).toBe('2')
 expect(buildOrganizationArtifactLibraryQuery({}).has('applicableAssessmentId')).toBe(false)
})