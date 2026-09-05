export type ArtifactInventorySortDirection =
  "asc" |
  "desc"


export type ArtifactInventorySortField =
  "name" |
  "artifactType" |
  "framework" |
  "objectiveMappingCount" |
  "assessmentUseCount" |
  "collectionMethod" |
  "lastUpdated" |
  "status"


export type ArtifactAssessmentUsageFilter =
  "used" |
  "unused"


export type ArtifactUpdatedRange =
  "7d" |
  "30d" |
  "90d"


export type OrganizationArtifactFilters = {

 status?:string

 artifactType?:string

 framework?:string

 collectionType?:string

 assessmentsUsing?:ArtifactAssessmentUsageFilter

 updatedRange?:ArtifactUpdatedRange

 sourceType?:string

}


export type ArtifactInventoryFilterOptions = {

 statuses:string[]

 artifactTypes:string[]

 frameworks:string[]

 collectionTypes:string[]

}


export type ArtifactInventoryFilters = {

 search:string

 status:string[]

 sourceType:string[]

}


export type ArtifactInventorySort = {

 field:ArtifactInventorySortField

 direction:ArtifactInventorySortDirection

}


export const emptyOrganizationArtifactFilters:
OrganizationArtifactFilters = {}


export const emptyArtifactInventoryFilters:
ArtifactInventoryFilters = {

 search:"",

 status:[],

 sourceType:[],

}


export const defaultArtifactInventorySort:
ArtifactInventorySort = {

 field:"name",

 direction:"asc",

}