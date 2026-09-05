import type {
 OrganizationArtifactFilters,
} from "./ArtifactInventoryFilterModel"


export type ArtifactSavedViewScope =
 "artifact"


export interface ArtifactSavedView {

 id:string

 name:string

 scope:ArtifactSavedViewScope

 filters:OrganizationArtifactFilters

}


export const DEFAULT_ARTIFACT_SAVED_VIEWS:
ArtifactSavedView[] = [

 {
  id:"default",
  name:"All Artifacts",
  scope:"artifact",
  filters:{},
 },

 {
  id:"draft",
  name:"Draft Artifacts",
  scope:"artifact",
  filters:{
   status:"Draft",
  },
 },

 {
  id:"published",
  name:"Published Artifacts",
  scope:"artifact",
  filters:{
   status:"Published",
  },
 },

 {
  id:"assessment-use",
  name:"Used in Assessments",
  scope:"artifact",
  filters:{
   assessmentsUsing:"used",
  },
 },

 {
  id:"recent",
  name:"Updated in Last 30 Days",
  scope:"artifact",
  filters:{
   updatedRange:"30d",
  },
 },

]
