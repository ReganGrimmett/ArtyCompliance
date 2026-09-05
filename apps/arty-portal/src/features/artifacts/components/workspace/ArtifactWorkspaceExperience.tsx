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
 getArtifactDefinitionRemovalPlan,
 listArtifactDefinitions,
 type ArtifactDefinitionRegistryState,
 type ArtifactDefinitionRemovalPlan,
} from "../../../../services/api/artifactDefinitions"
import type {
 OrganizationArtifactLibraryItem,
} from "../../../../services/api/organizationArtifacts"

import type {
 ArtifactApplicabilityDefinition,
} from "../../../../services/api/artifactApplicabilityConfiguration"

import {
 useArtySession,
} from "../../../../auth/ArtySessionContext"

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

import {
 deleteArtifactWorkspaceDefinition,
 retireArtifactWorkspaceDefinition,
} from "../../models/artifactWorkspaceCommands"
import ArtifactDefinitionInventory from "./ArtifactDefinitionInventory"

import ArtifactDefinitionRemovalDialog from "./ArtifactDefinitionRemovalDialog"
import ArtifactSettingsWorkspace from "../settings/ArtifactSettingsWorkspace"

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
  removalDefinition,
  setRemovalDefinition,
 ] = useState<
  ArtifactDefinitionRegistryState |
  null
 >(null)


 const [
  removalPlan,
  setRemovalPlan,
 ] = useState<
  ArtifactDefinitionRemovalPlan |
  null
 >(null)


 const [
  removalLoading,
  setRemovalLoading,
 ] = useState(false)


 const [
  removalBusy,
  setRemovalBusy,
 ] = useState(false)


 const [
  removalError,
  setRemovalError,
 ] = useState<string | null>(
  null,
 )


 const [
  lifecycleMessage,
  setLifecycleMessage,
 ] = useState<string | null>(
  null,
 )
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
      definitionResult,
      applicabilityDefinitionResult,
     ] = await Promise.all([
      artifactWorkspaceService.loadInventory(
       organizationId,
       {
        search:
         artifactSearch,

        includeArchived:
         showArchived,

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
 const handleArtifactOpen = (
  item:ArtifactInventoryItem,
  tab:ArtifactWorkspaceTab = "overview",
 ) => {

  if(
   item.kind !==
    "organizationArtifact"
  ){

   setWorkspaceError(
    "Only canonical Organization Artifacts can be opened from the Organization Artifact inventory.",
   )

   return
  }


  navigate(
   buildArtifactWorkspaceRoute(
    item.artifact.artifactId,
    tab,
   ),
  )

 }

const handleArtifactEdit = (
  definition:
   ArtifactDefinitionRegistryState,
 ) => {

  navigate(
   `/artifacts/create?definitionId=${definition.id}`,
  )

 }
 const handleArtifactDelete =
  async (
   definition:
    ArtifactDefinitionRegistryState,
  ) => {

   if(!organizationId){
    setWorkspaceError(
     "No target Organization context is available.",
    )
    return
   }


   setRemovalDefinition(
    definition,
   )

   setRemovalPlan(
    null,
   )

   setRemovalError(
    null,
   )

   setLifecycleMessage(
    null,
   )

   setRemovalLoading(
    true,
   )


   try {

    const plan =
     await getArtifactDefinitionRemovalPlan(
      organizationId,
      definition.id,
     )


    setRemovalPlan(
     plan,
    )

   }
   catch(caught){

    console.error(
     "Artifact Definition removal planning failed",
     caught,
    )

    setRemovalError(
     caught instanceof Error
      ? caught.message
      : "Unable to determine whether this Artifact Definition can be deleted or must be retired.",
    )

   }
   finally {

    setRemovalLoading(
     false,
    )

   }

  }


 const closeRemovalDialog = () => {

  if(removalBusy){
   return
  }


  setRemovalDefinition(
   null,
  )

  setRemovalPlan(
   null,
  )

  setRemovalError(
   null,
  )

 }


 const confirmArtifactRemoval =
  async () => {

   if(
    !organizationId ||
    !removalDefinition ||
    !removalPlan ||
    removalPlan.action ===
     "None"
   ){
    return
   }


   setRemovalBusy(
    true,
   )

   setRemovalError(
    null,
   )


   try {

    if(
     removalPlan.action ===
      "Delete"
    ){

     await deleteArtifactWorkspaceDefinition(
      organizationId,
      removalDefinition.id,
      removalDefinition.concurrencyToken,
     )

     setLifecycleMessage(
      `Artifact Definition "${removalDefinition.key}" was deleted.`,
     )

    }
    else {

     await retireArtifactWorkspaceDefinition(
      organizationId,
      removalDefinition.id,
      removalDefinition.concurrencyToken,
     )

     setLifecycleMessage(
      `Artifact Definition "${removalDefinition.key}" was retired.`,
     )

    }


    setRemovalDefinition(
     null,
    )

    setRemovalPlan(
     null,
    )

    await refreshWorkspace()

   }
   catch(caught){

    console.error(
     "Artifact Definition removal failed",
     caught,
    )

    setRemovalError(
     caught instanceof Error
      ? caught.message
      : "Unable to apply the Artifact Definition lifecycle action.",
    )

   }
   finally {

    setRemovalBusy(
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
           No organization artifacts are available. Create an organization artifact to begin managing reusable technical evidence.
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
            handleArtifactEdit
           }
           onDelete={
            handleArtifactDelete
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


   <ArtifactDefinitionRemovalDialog
    open={
     Boolean(
      removalDefinition,
     )
    }
    definition={
     removalDefinition
    }
    plan={
     removalPlan
    }
    loading={
     removalLoading
    }
    busy={
     removalBusy
    }
    error={
     removalError
    }
    onCancel={
     closeRemovalDialog
    }
    onConfirm={
     () => {
      void confirmArtifactRemoval()
     }
    }
   />

  </EnterpriseWorkspaceLayout>

 )

}
