import AddRoundedIcon from "@mui/icons-material/AddRounded"
import ArrowBackRoundedIcon from "@mui/icons-material/ArrowBackRounded"
import SettingsRoundedIcon from "@mui/icons-material/SettingsRounded"

import {
 Alert,
 Button,
 CircularProgress,
 Stack,
 Typography,
} from "@mui/material"

import {
 useCallback,
 useEffect,
 useState,
} from "react"

import {
 useNavigate,
 useSearchParams,
} from "react-router-dom"

import {
 listArtifactDefinitions,
 type ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import {
 archiveOrganizationArtifact,
 deleteOrganizationArtifact,
 restoreDeletedOrganizationArtifact,
 restoreOrganizationArtifact,
 getOrganizationArtifactLibrarySummary,
 type OrganizationArtifactLibrarySummary,
 type OrganizationArtifactLibraryItem,
} from "../../../../services/api/organizationArtifacts"

import type {
 ArtifactApplicabilityDefinition,
} from "../../../../services/api/artifactApplicabilityConfiguration"

import {
 useArtySession,
} from "../../../../auth/ArtySessionContext"

import {
 artyPermissions,
 hasPermission,
} from "../../../../auth/permissions"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"

import {
 useWorkspaceQuery,
} from "../../../shared/enterprise/hooks/useWorkspaceQuery"

import {
 useWorkspacePreferences,
} from "../../../shared/enterprise/hooks/useWorkspacePreferences"

import {
 useWorkspaceCapability,
} from "../../../shared/enterprise/hooks/useWorkspaceCapability"

import {
 useWorkspaceCapabilities,
} from "../../../shared/enterprise/hooks/useWorkspaceCapabilities"

import {
 artifactLibraryItemToWorkspaceObject,
} from "../../models/artifactWorkspaceAdapters"

import {
 ArtifactWorkspaceService,
} from "../../services/artifactWorkspaceService"

import {
 ArtifactApplicabilitySettingsService,
} from "../../services/artifactApplicabilitySettingsService"


import ArtifactDefinitionInventory from "./ArtifactDefinitionInventory"

import ArtifactSettingsWorkspace from "../settings/ArtifactSettingsWorkspace"

import OrganizationArtifactLifecycleDialog from './OrganizationArtifactLifecycleDialog'

import type {
 OrganizationArtifactLifecycleDialogAction,
} from './OrganizationArtifactLifecycleDialog'

import {
 createArtifactInventoryItems,
 type ArtifactInventoryItem,
} from "./ArtifactInventoryItemModel"

import {
 buildArtifactWorkspaceRoute,
 type ArtifactWorkspaceTab,
} from "../../models/artifactWorkspaceRouteModel"

import {
 createArtifactInventoryFilterOptions,
} from "./ArtifactInventoryCardViewModel"

import ArtifactInventoryFilters from "./ArtifactInventoryFilters"

import {
 buildArtifactApplicabilityFilterTokens,
 defaultArtifactInventorySort,
 emptyOrganizationArtifactFilters,
 type ArtifactInventorySort,
 type OrganizationArtifactFilters,
} from "./ArtifactInventoryFilterModel"

import {
 DEFAULT_ARTIFACT_SAVED_VIEWS,
} from "./ArtifactInventorySavedViews"

import ArtifactInventoryLandingSummary from "./ArtifactInventoryLandingSummary"

import ArtifactInventoryToolbar, {
 type ArtifactCardSize,
 type ArtifactViewMode,
} from "./ArtifactInventoryToolbar"
import {
 readArtifactInventoryPresentationPreference,
 writeArtifactInventoryPresentationPreference,
} from "./ArtifactInventoryPreferenceModel"


export default function ArtifactWorkspaceExperience(){

 const navigate =
  useNavigate()


 const [
  searchParams,
  setSearchParams,
 ] = useSearchParams()


 const {
  context,
 } = useArtySession()


 const organizationId =
  context?.targetOrganizationId ??
  ""


 const {
  can,
 } = useWorkspaceCapabilities()


 const canManageArtifactSettings =
  can(
   "canManageArtifacts",
  )

 const canMutateArtifacts =
  hasPermission(
   context?.permissions,
   artyPermissions.artifactUpload,
  )

 const canGovernArtifacts =
  hasPermission(
   context?.permissions,
   artyPermissions.artifactGovernanceManage,
  )


 const workspaceView =
  searchParams.get(
   "view",
  ) === "settings"
   ? "settings"
   : "inventory"


  const providerActorOrganizationId =
   context?.accessPath ===
     "ProviderDelegated" &&
   context?.actorOrganizationId &&
   context.actorOrganizationId !==
     organizationId
    ? context.actorOrganizationId
    : null


 const [
  artifactSearch,
  setArtifactSearch,
 ] = useState("")


 const [
  activeSavedViewId,
  setActiveSavedViewId,
 ] = useState<string>(
  "default",
 )


 const [
  artifactViewMode,
  setArtifactViewMode,
 ] = useState<ArtifactViewMode>(
   () =>
    readArtifactInventoryPresentationPreference()
     .viewMode,
  )


 const [
  artifactDensity,
  setArtifactDensity,
 ] = useState<ArtifactCardSize>(
   () =>
    readArtifactInventoryPresentationPreference()
     .cardSize,
  )


 const [
  artifactSort,
  setArtifactSort,
 ] = useState<ArtifactInventorySort>(
  defaultArtifactInventorySort,
 )


 const [
  artifactPage,
  setArtifactPage,
 ] = useState(
  0,
 )


 const [
  artifactPageSize,
  setArtifactPageSize,
 ] = useState(
  25,
 )


 const [
  artifactTotalCount,
  setArtifactTotalCount,
 ] = useState(
  0,
 )


 const [
  artifactSummary,
  setArtifactSummary,
 ] = useState<OrganizationArtifactLibrarySummary>({
  totalArtifacts:0,
  activeArtifacts:0,
  draftArtifacts:0,
  changesRequested:0,
 })

 const [
  showArchived,
  setShowArchived,
 ] = useState(
  false,
 )


 useEffect(
  () => {

   writeArtifactInventoryPresentationPreference({
    viewMode:
     artifactViewMode,

    cardSize:
     artifactDensity,
   })

  },
  [
   artifactViewMode,
   artifactDensity,
  ],
 )



 const [
  filtersOpen,
  setFiltersOpen,
 ] = useState(false)


 const [
  artifactFilters,
  setArtifactFilters,
 ] = useState<OrganizationArtifactFilters>(
  emptyOrganizationArtifactFilters,
 )


 const [
  applicabilityDefinitions,
  setApplicabilityDefinitions,
 ] = useState<
  ArtifactApplicabilityDefinition[]
 >(
  [],
 )


 const [
  workspaceDefinitions,
  setWorkspaceDefinitions,
 ] = useState<OrganizationArtifactLibraryItem[]>(
  [],
 )


 const [
  definitionInventory,
  setDefinitionInventory,
 ] = useState<ArtifactDefinitionRegistryState[]>(
  [],
 )


 const [
  workspaceLoading,
  setWorkspaceLoading,
 ] = useState(false)


 const [
  workspaceError,
  setWorkspaceError,
 ] = useState<string | null>(
  null,
 )
 const [
  showDeleted,
  setShowDeleted,
 ] = useState(false)

 const [
  lifecycleTarget,
  setLifecycleTarget,
 ] = useState<
  ArtifactInventoryItem |
  null
 >(null)

 const [
  inventoryLifecycleAction,
  setInventoryLifecycleAction,
 ] = useState<
  OrganizationArtifactLifecycleDialogAction |
  null
 >(null)

 const [
  lifecycleBusy,
  setLifecycleBusy,
 ] = useState(false)

 const [
  lifecycleError,
  setLifecycleError,
 ] = useState<string | null>(
  null,
 )

 const [
  lifecycleMessage,
  setLifecycleMessage,
 ] = useState<string | null>(
  null,
 )

 const recoveryView =
  canGovernArtifacts &&
  showDeleted

 const refreshWorkspace =
  useCallback(
   async () => {

    if(!organizationId){

     setWorkspaceDefinitions(
      [],
     )

     setDefinitionInventory(
      [],
     )

     setApplicabilityDefinitions(
      [],
     )

     setArtifactTotalCount(
      0,
     )

     return
    }


    setWorkspaceLoading(
     true,
    )

    setWorkspaceError(
     null,
    )


    try {

     const artifactWorkspaceService =
      new ArtifactWorkspaceService()


     const updatedWithinDays =
      artifactFilters.updatedRange ===
       "7d"
       ? 7
       :
      artifactFilters.updatedRange ===
       "30d"
       ? 30
       :
      artifactFilters.updatedRange ===
       "90d"
       ? 90
       : undefined


     const applicabilityFilterTokens =
      buildArtifactApplicabilityFilterTokens(
       artifactFilters,
      )


     const [
      workspaceResult,
      summaryResult,
      definitionResult,
      applicabilityDefinitionResult,
     ] = await Promise.all([
      artifactWorkspaceService.loadInventory(
       organizationId,
       {
        search:
         artifactSearch,

        includeArchived:
         recoveryView
          ? true
          : showArchived,

        includeDeleted:
         recoveryView,

        deletedOnly:
         recoveryView,

        status:
         artifactFilters.status,

        artifactType:
         artifactFilters.artifactType,

        framework:
         artifactFilters.framework,

        collectionMethod:
         artifactFilters.collectionType,

        assessmentUsage:
         artifactFilters.assessmentsUsing,

        updatedWithinDays,

        sourceType:
          artifactFilters.sourceType,

         applicability:
          applicabilityFilterTokens,

        sortField:
         artifactSort.field,

        sortDirection:
         artifactSort.direction,

        page:
         artifactPage +
         1,

        pageSize:
         artifactPageSize,
       },
      ),

      getOrganizationArtifactLibrarySummary(
       organizationId,
      ),

      listArtifactDefinitions(
        organizationId,
       ),

       ArtifactApplicabilitySettingsService
        .listDefinitions(
         organizationId,
         false,
         false,
        ),
     ])


     setArtifactTotalCount(
      workspaceResult.totalCount,
     )


     setArtifactSummary(
      summaryResult,
     )

     setDefinitionInventory(
       definitionResult,
      )

     setApplicabilityDefinitions(
      applicabilityDefinitionResult,
     )


     const maximumPage =
      Math.max(
       0,
       Math.ceil(
        workspaceResult.totalCount /
         artifactPageSize,
       ) -
        1,
      )


     if(
      artifactPage >
       maximumPage
     ){

      setWorkspaceDefinitions(
       [],
      )

      setArtifactPage(
       maximumPage,
      )

      return
     }


     setWorkspaceDefinitions(
      workspaceResult.items,
     )

    }
    catch(error){

     console.error(
      "Artifact workspace inventory loading failed",
      error,
     )

     setWorkspaceError(
      "Unable to load organization artifacts.",
     )

     setWorkspaceDefinitions(
      [],
     )

     setDefinitionInventory(
      [],
     )

     setApplicabilityDefinitions(
      [],
     )

     setArtifactTotalCount(
      0,
     )

    }
    finally {

     setWorkspaceLoading(
      false,
     )

    }

   },
   [
    organizationId,
    artifactSearch,
    artifactFilters,
    artifactSort,
    artifactPage,
    artifactPageSize,
    showArchived,
    recoveryView,
   ],
  )



 useEffect(
  () => {

   let cancelled =
    false


   queueMicrotask(
    () => {

     if(cancelled){
      return
     }

     void refreshWorkspace()

    },
   )


   return () => {

    cancelled =
     true

   }

  },
  [
   refreshWorkspace,
  ],
 )


 useEffect(
  () => {

   if(
    searchParams.get("refresh") !==
    "true"
   ){
    return
   }


   let cancelled =
    false


   queueMicrotask(
    () => {

     if(cancelled){
      return
     }


     void refreshWorkspace()


     setSearchParams(
      {},
      {
       replace:true,
      },
     )

    },
   )


   return () => {

    cancelled =
     true

   }

  },
  [
   refreshWorkspace,
   searchParams,
   setSearchParams,
  ],
 )


 const organizationArtifacts =
  workspaceDefinitions

 const organizationDefinitions =
  definitionInventory


 const inventoryItems =
  createArtifactInventoryItems(
   organizationArtifacts,
   organizationDefinitions,
  )
  .filter(
   item =>
    item.kind ===
     "organizationArtifact",
  )


 useWorkspaceQuery(
  organizationArtifacts.map(
   artifactLibraryItemToWorkspaceObject,
  ),
 )

 useWorkspacePreferences()

 useWorkspaceCapability(
  "artifacts",
 )


 const setWorkspaceView = (
  view:
   "inventory" |
   "settings",
 ) => {

  const next =
   new URLSearchParams(
    searchParams,
   )


  if(
   view ===
   "settings"
  ){

   next.set(
    "view",
    "settings",
   )

  }
  else {

   next.delete(
    "view",
   )

  }


  next.delete(
   "refresh",
  )


  setSearchParams(
   next,
   {
    replace:true,
   },
  )

 }
 function requireOrganizationArtifact(
  item:ArtifactInventoryItem,
 ){
  return item.kind ===
   "organizationArtifact"
    ? item.artifact
    : null
 }

 function lifecycleFailureMessage(
  caught:unknown,
 ){
  if(
   typeof caught ===
    "object" &&
   caught !== null &&
   "response" in caught
  ){
   const response =
    (
     caught as {
      response?:{
       data?:{
        error?:string
        detail?:string
        title?:string
       }
      }
     }
    ).response

   return (
    response?.data?.error ??
    response?.data?.detail ??
    response?.data?.title ??
    "Unable to apply the Artifact lifecycle action."
   )
  }

  return caught instanceof Error
   ? caught.message
   : "Unable to apply the Artifact lifecycle action."
 }

 const handleArtifactOpen = (
  item:ArtifactInventoryItem,
  tab:ArtifactWorkspaceTab = "overview",
 ) => {
  const artifact =
   requireOrganizationArtifact(
    item,
   )

  if(
   !artifact ||
   artifact.isDeleted
  ){
   return
  }

  navigate(
   buildArtifactWorkspaceRoute(
    artifact.artifactId,
    tab,
   ),
  )
 }
 const handleArtifactEdit = (
  item:ArtifactInventoryItem,
 ) => {
  const artifact =
   requireOrganizationArtifact(
    item,
   )

  if(
   !artifact ||
   artifact.isArchived ||
   artifact.isDeleted
  ){
   return
  }

  navigate(
   `/artifacts/${artifact.artifactId}/edit`,
  )
 }


 const handleArtifactDuplicate = (
  item:ArtifactInventoryItem,
 ) => {
  const artifact =
   requireOrganizationArtifact(
    item,
   )

  if(
   !artifact ||
   artifact.isDeleted
  ){
   return
  }

  const route =
   buildArtifactWorkspaceRoute(
    artifact.artifactId,
    "overview",
   )

  navigate(
   `${route}&duplicate=true`,
  )
 }
 function openLifecycleDialog(
  item:ArtifactInventoryItem,
  action:
   OrganizationArtifactLifecycleDialogAction,
 ){
  setLifecycleTarget(
   item,
  )

  setInventoryLifecycleAction(
   action,
  )

  setLifecycleError(
   null,
  )

  setLifecycleMessage(
   null,
  )
 }

 function closeLifecycleDialog(){
  if(lifecycleBusy){
   return
  }

  setLifecycleTarget(
   null,
  )

  setInventoryLifecycleAction(
   null,
  )

  setLifecycleError(
   null,
  )
 }

 const handleArtifactRestore =
  async (
   item:ArtifactInventoryItem,
  ) => {
   const artifact =
    requireOrganizationArtifact(
     item,
    )

   if(
    !organizationId ||
    !artifact ||
    !artifact.isArchived ||
    artifact.isDeleted
   ){
    return
   }

   setWorkspaceError(
    null,
   )

   setLifecycleMessage(
    null,
   )

   try {
    await restoreOrganizationArtifact(
     organizationId,
     artifact.artifactId,
     artifact.concurrencyToken,
    )

    setLifecycleMessage(
     `Artifact "${artifact.name}" was restored.`,
    )

    await refreshWorkspace()
   }
   catch(caught){
    setWorkspaceError(
     lifecycleFailureMessage(
      caught,
     ),
    )
   }
  }

 const confirmInventoryLifecycle =
  async (
   reason:string,
  ) => {
   const item =
    lifecycleTarget

   const action =
    inventoryLifecycleAction

   const artifact =
    item
     ? requireOrganizationArtifact(
        item,
       )
     : null

   if(
    !organizationId ||
    !artifact ||
    !action ||
    lifecycleBusy
   ){
    return
   }

   setLifecycleBusy(
    true,
   )

   setLifecycleError(
    null,
   )

   try {
    if(
     action ===
      "archive"
    ){
     await archiveOrganizationArtifact(
      organizationId,
      artifact.artifactId,
      artifact.concurrencyToken,
      reason.trim() ||
       null,
     )

     setLifecycleMessage(
      `Artifact "${artifact.name}" was archived.`,
     )
    }

    if(
     action ===
      "delete"
    ){
     await deleteOrganizationArtifact(
      organizationId,
      artifact.artifactId,
      artifact.concurrencyToken,
      reason.trim(),
     )

     setLifecycleMessage(
      `Artifact "${artifact.name}" was deleted.`,
     )
    }

    if(
     action ===
      "restore-deleted"
    ){
     await restoreDeletedOrganizationArtifact(
      organizationId,
      artifact.artifactId,
      artifact.concurrencyToken,
     )

     setLifecycleMessage(
      `Deleted Artifact "${artifact.name}" was restored.`,
     )
    }

    setLifecycleTarget(
     null,
    )

    setInventoryLifecycleAction(
     null,
    )

    await refreshWorkspace()
   }
   catch(caught){
    setLifecycleError(
     lifecycleFailureMessage(
      caught,
     ),
    )
   }
   finally {
    setLifecycleBusy(
     false,
    )
   }
  }


const filterOptions =
  createArtifactInventoryFilterOptions(
   inventoryItems,
  )


 const filteredInventoryItems =
  inventoryItems

 const {
   applicability:
    activeApplicabilityFilters,
   ...fixedArtifactFilters
  } = artifactFilters

  const filterCount =
   Object.values(
    fixedArtifactFilters,
   )
   .filter(
    value =>
     Boolean(value),
   )
   .length +
   Object.values(
    activeApplicabilityFilters ??
    {},
   )
   .filter(
    values =>
     values.length > 0,
   )
   .length


 return (

  <EnterpriseWorkspaceLayout
   title="Artifacts"
   description={
    workspaceView ===
    "settings"
     ? "Manage Artifact workspace configuration and governed Artifact Types."
     : "Manage organization-defined technical artifacts used across assessments and control mappings."
   }
  >

   <Stack
    spacing={2.25}
    sx={{
     width:"100%",
    }}
   >

    <Stack
     direction={{
      xs:"column",
      sm:"row",
     }}
     spacing={1.5}
     sx={{
      alignItems:{
       xs:"stretch",
       sm:"center",
      },
      justifyContent:"flex-end",
     }}
    >

     {
      workspaceView ===
      "settings"
       ? (

        <Button
         variant="outlined"
         startIcon={
          <ArrowBackRoundedIcon />
         }
         onClick={
          () =>
           setWorkspaceView(
            "inventory",
           )
         }
         sx={{
          minHeight:42,
          whiteSpace:"nowrap",
         }}
        >
         Back to Artifacts
        </Button>

       )
       : (

        <>

         <Button
          variant="outlined"
          startIcon={
           <SettingsRoundedIcon />
          }
          onClick={
           () =>
            setWorkspaceView(
             "settings",
            )
          }
          sx={{
           minHeight:42,
           whiteSpace:"nowrap",
          }}
         >
          Artifact Settings
         </Button>

         {canGovernArtifacts && (
          <Button
           variant={
            recoveryView
             ? "contained"
             : "outlined"
           }
           onClick={() => {
            const next =
             !showDeleted

            setShowDeleted(
             next,
            )

            setShowArchived(
             false,
            )

            setArtifactSearch(
             "",
            )

            setArtifactFilters(
             emptyOrganizationArtifactFilters,
            )

            setFiltersOpen(
             false,
            )

            setActiveSavedViewId(
             "default",
            )

            setArtifactPage(
             0,
            )
           }}
           sx={{
            minHeight:42,
            whiteSpace:"nowrap",
           }}
          >
           {recoveryView
            ? "Back to Active Artifacts"
            : "Deleted Recovery"}
          </Button>
         )}

         {!recoveryView && (
          <Button
           variant="contained"
           startIcon={
            <AddRoundedIcon />
           }
           onClick={
            () =>
             navigate(
              "/artifacts/create",
             )
           }
           sx={{
            minHeight:42,
            whiteSpace:"nowrap",
           }}
          >
           New Organization Artifact
          </Button>
         )}

        </>

       )
     }

    </Stack>


    {
     workspaceView ===
     "settings"
      ? (

       organizationId
        ? (

         <ArtifactSettingsWorkspace
          key={JSON.stringify([organizationId, searchParams.get('settingsTab')])}
          initialTab={searchParams.get('settingsTab') === 'applicability' ? 'applicability' : 'types'}
          organizationId={
           organizationId
          }
          canManage={
           canManageArtifactSettings
          }
          actorOrganizationId={
            providerActorOrganizationId
           }
         />

        )
        : (

         <Alert severity="error">
          No target Organization context is available. Artifact Settings cannot be loaded.
         </Alert>

        )

      )
      : (

       <>

        <Alert
         severity="info"
         variant="outlined"
        >
         Provider-owned Artifact Definitions are not promoted into this Organization Artifact inventory. Organization-owned Artifacts remain visible regardless of definition source.
        </Alert>

        {recoveryView && (
         <Alert
          severity="warning"
          variant="outlined"
         >
          You are viewing recoverable deleted Artifacts. This governance-only recovery view is a filtered projection of the same Artifact inventory and is not a separate navigation destination.
         </Alert>
        )}
        {
         lifecycleMessage && (

          <Alert
           severity="success"
           variant="outlined"
          >
           {lifecycleMessage}
          </Alert>

         )
        }



        <ArtifactInventoryLandingSummary
         summary={
          artifactSummary
         }



          totalCount={



            artifactTotalCount



          }



          loadedCount={



            inventoryItems.length



          }



          page={



            artifactPage



          }



          pageSize={



            artifactPageSize



          }



          viewMode={



            artifactViewMode



          }



          cardSize={



            artifactDensity



          }



          filterCount={



            filterCount



          }



          searchActive={



            Boolean(



              artifactSearch.trim(),



            )



          }



        />




        <ArtifactInventoryToolbar
         search={
          artifactSearch
         }
         onSearchChange={
          value => {

           setArtifactSearch(
            value,
           )

            setArtifactPage(
             0,
            )

           setActiveSavedViewId(
            "",
           )

          }
         }
         filtersOpen={
          filtersOpen
         }
         filterCount={
          filterCount
         }
         onToggleFilters={
          () =>
           setFiltersOpen(
            value =>
             !value,
           )
         }
         savedViews={
          DEFAULT_ARTIFACT_SAVED_VIEWS
         }
         activeSavedViewId={
          activeSavedViewId
         }
         onApplySavedView={
          view => {

           setArtifactFilters(
            view.filters,
           )

            setArtifactPage(
             0,
            )

           setActiveSavedViewId(
            view.id,
           )

           setFiltersOpen(
            Object.keys(
             view.filters,
            ).length > 0,
           )

          }
         }
         showArchived={
          showArchived
         }
         onShowArchivedChange={
          value => {

           setShowArchived(
            value,
           )

           setArtifactPage(
            0,
           )

          }
         }
         showArchivedDisabled={
          recoveryView
         }
         viewMode={
          artifactViewMode
         }
         onViewModeChange={
          setArtifactViewMode
         }
         cardSize={
          artifactDensity
         }
         onCardSizeChange={
          setArtifactDensity
         }
        />


        {
         filtersOpen && (

          <ArtifactInventoryFilters
           filters={
            artifactFilters
           }
           options={
            filterOptions
           }
            applicabilityDefinitions={
             applicabilityDefinitions
            }
           onChange={
            value => {

             setArtifactFilters(
              value,
             )

              setArtifactPage(
               0,
              )

             setActiveSavedViewId(
              "",
             )

            }
           }
           onClear={
            () => {

             setArtifactFilters(
              emptyOrganizationArtifactFilters,
             )

              setArtifactPage(
               0,
              )

             setActiveSavedViewId(
              "default",
             )

            }
           }
           onClose={
            () =>
             setFiltersOpen(
              false,
             )
           }
          />

         )
        }


        {
         workspaceLoading && (

          <Stack
           direction="row"
           spacing={1.5}
           sx={{
            alignItems:"center",
           }}
          >

           <CircularProgress
            size={20}
           />

           <Typography
            variant="body2"
            color="text.secondary"
           >
            Loading organization artifacts...
           </Typography>

          </Stack>

         )
        }


        {
         workspaceError && (

          <Alert
           severity="error"
          >
           {workspaceError}
          </Alert>

         )
        }


        {
         !workspaceLoading &&
         !workspaceError &&
         inventoryItems.length === 0 && (

          <Alert
           severity="info"
          >
           {recoveryView
             ? "No recoverable deleted Artifacts are available."
             : "No organization artifacts are available. Create an organization artifact to begin managing reusable technical evidence."}
          </Alert>

         )
        }


        {
         !workspaceLoading &&
         !workspaceError &&
         inventoryItems.length > 0 &&
         filteredInventoryItems.length === 0 && (

          <Alert
           severity="info"
          >
           No organization artifacts match the current filters.
          </Alert>

         )
        }


        {
         !workspaceLoading &&
         !workspaceError &&
         filteredInventoryItems.length > 0 && (

          <ArtifactDefinitionInventory
           items={
            filteredInventoryItems
           }
           onOpen={
            handleArtifactOpen
           }
           onOpenTab={
            handleArtifactOpen
           }
           onEdit={
            canMutateArtifacts &&
            !recoveryView
             ? handleArtifactEdit
             : undefined
           }
           onDuplicate={
            canMutateArtifacts &&
            !recoveryView
             ? handleArtifactDuplicate
             : undefined
           }
           onArchive={
            canMutateArtifacts &&
            !recoveryView
             ? item =>
                openLifecycleDialog(
                 item,
                 "archive",
                )
             : undefined
           }
           onRestore={
            canMutateArtifacts &&
            !recoveryView
             ? item =>
                void handleArtifactRestore(
                 item,
                )
             : undefined
           }
           onDelete={
            canGovernArtifacts &&
            !recoveryView
             ? item =>
                openLifecycleDialog(
                 item,
                 "delete",
                )
             : undefined
           }
           onRestoreDeleted={
            canGovernArtifacts &&
            recoveryView
             ? item =>
                openLifecycleDialog(
                 item,
                 "restore-deleted",
                )
             : undefined
           }
           viewMode={
            artifactViewMode
           }
           density={
            artifactDensity
           }
           sort={
            artifactSort
           }
           onSortChange={
            value => {

             setArtifactSort(
              value,
             )

             setArtifactPage(
              0,
             )

            }
           }
           totalCount={
            artifactTotalCount
           }
           page={
            artifactPage
           }
           pageSize={
            artifactPageSize
           }
           onPageChange={
            setArtifactPage
           }
           onPageSizeChange={
            value => {

             setArtifactPageSize(
              value,
             )

             setArtifactPage(
              0,
             )

            }
           }
          />

         )
        }

       </>

      )
    }   </Stack>
   <OrganizationArtifactLifecycleDialog
    key={
     inventoryLifecycleAction ??
     "artifact-inventory-lifecycle-closed"
    }
    open={
     Boolean(
      lifecycleTarget &&
      inventoryLifecycleAction,
     )
    }
    action={
     inventoryLifecycleAction
    }
    artifact={
     lifecycleTarget?.kind ===
      "organizationArtifact"
       ? lifecycleTarget.artifact
       : null
    }
    busy={
     lifecycleBusy
    }
    error={
     lifecycleError
    }
    onCancel={
     closeLifecycleDialog
    }
    onConfirm={
     reason =>
      void confirmInventoryLifecycle(
       reason,
      )
    }
   />

  </EnterpriseWorkspaceLayout>

 )

}
