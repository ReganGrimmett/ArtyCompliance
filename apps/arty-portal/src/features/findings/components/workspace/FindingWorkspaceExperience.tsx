import {
  useEffect,
  useMemo,
  useState,
} from "react"

import {
  Alert,
  Button,
  Card,
  CardContent,
  Checkbox,
  FormControlLabel,
  Stack,
  TablePagination,
  TextField,
  Typography,
} from "@mui/material"

import {
  useNavigate,
} from "react-router-dom"

import {
  useArtySession,
} from "../../../../auth/ArtySessionContext"

import {
  getFindingInventory,
  getFindingsWorkspace,
  type FindingInventoryItem,
  type FindingInventoryResponse,
  type FindingInventorySort,
  type FindingWorkspaceReadModel,
  type InventorySortDirection,
} from "../../../../services/api/findingsWorkspace"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"
import WorkspaceBoundaryGuard from "../../../shared/enterprise/components/WorkspaceBoundaryGuard"
import WorkspaceSavedViewSelector from "../../../shared/enterprise/components/WorkspaceSavedViewSelector"
import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"

import type {
  WorkspaceTableColumn,
} from "../../../shared/enterprise/models/workspaceTableModel"

import FindingRiskSummaryCards from "../FindingRiskSummaryCards"


type FindingViewPreset = {
  id:string
  name:string
  status?:string
  severity?:string
}


const findingViews:
FindingViewPreset[] =
[
  {
    id:"open",
    name:"Open Findings",
    status:"Open",
  },
  {
    id:"critical",
    name:"Critical Findings",
    severity:"Critical",
  },
  {
    id:"high-risk",
    name:"High Risk",
    severity:"High",
  },
]


function formatDate(
  value:string|null,
){
  if(!value){
    return "—"
  }

  const date=
    new Date(
      value,
    )

  if(Number.isNaN(date.getTime())){
    return value
  }

  return date.toLocaleDateString()
}


const findingColumns:
WorkspaceTableColumn<FindingInventoryItem>[] =
[
  {
    field:"reference",
    label:"Reference",
    sortable:true,
    width:120,
    getValue:row=>row.referenceCode,
  },
  {
    field:"title",
    label:"Finding",
    sortable:true,
    width:240,
    getValue:row=>row.title,
  },
  {
    field:"assessment",
    label:"Assessment",
    sortable:true,
    width:200,
    getValue:row=>row.assessmentName,
  },
  {
    field:"severity",
    label:"Severity",
    sortable:true,
    width:110,
    getValue:row=>row.severityKey ?? "",
    renderCell:row=>row.severityKey ?? "—",
  },
  {
    field:"status",
    label:"Status",
    sortable:true,
    width:130,
    getValue:row=>row.lifecycleState,
  },
  {
    field:"type",
    label:"Type",
    sortable:false,
    width:130,
    getValue:row=>row.findingTypeKey,
  },
  {
    field:"updated",
    label:"Last Updated",
    sortable:true,
    width:130,
    getValue:row=>
      row.updatedAtUtc ??
      row.createdAtUtc,
    renderCell:row=>
      formatDate(
        row.updatedAtUtc ??
        row.createdAtUtc,
      ),
  },
]


export default function FindingWorkspaceExperience(){
  const navigate=
    useNavigate()

  const {
    context,
  }=useArtySession()

  const organizationId=
    context?.targetOrganizationId ??
    null

  const [
    workspace,
    setWorkspace,
  ]=
    useState<FindingWorkspaceReadModel|null>(
      null,
    )

  const [
    inventory,
    setInventory,
  ]=
    useState<FindingInventoryResponse|null>(
      null,
    )

  const [
    search,
    setSearch,
  ]=
    useState("")

  const [
    debouncedSearch,
    setDebouncedSearch,
  ]=
    useState("")

  const [
    status,
    setStatus,
  ]=
    useState("")

  const [
    severity,
    setSeverity,
  ]=
    useState("")

  const [
    includeArchived,
    setIncludeArchived,
  ]=
    useState(false)

  const [
    selectedViewId,
    setSelectedViewId,
  ]=
    useState("")

  const [
    sortBy,
    setSortBy,
  ]=
    useState<FindingInventorySort>(
      "updated",
    )

  const [
    sortDirection,
    setSortDirection,
  ]=
    useState<InventorySortDirection>(
      "desc",
    )

  const [
    page,
    setPage,
  ]=
    useState(1)

  const [
    pageSize,
    setPageSize,
  ]=
    useState(50)

  const [
    refreshKey,
    setRefreshKey,
  ]=
    useState(0)

  const [
    summaryLoading,
    setSummaryLoading,
  ]=
    useState(false)

  const [
    inventoryLoading,
    setInventoryLoading,
  ]=
    useState(false)

  const [
    summaryError,
    setSummaryError,
  ]=
    useState<string|null>(
      null,
    )

  const [
    inventoryError,
    setInventoryError,
  ]=
    useState<string|null>(
      null,
    )


  const hasFilters=
    Boolean(
      search.trim() ||
      status.trim() ||
      severity.trim() ||
      includeArchived ||
      selectedViewId,
    )


  useEffect(
    ()=>{
      const timer=
        window.setTimeout(
          ()=>{
            setDebouncedSearch(
              search.trim(),
            )
          },
          300,
        )

      return ()=>{
        window.clearTimeout(
          timer,
        )
      }
    },
    [
      search,
    ],
  )


  useEffect(
    ()=>{

      if(!organizationId){
        return
      }

      const activeOrganizationId=
        organizationId

      let active=true

      async function load(){
        setSummaryLoading(
          true,
        )

        setSummaryError(
          null,
        )

        try{
          const result=
            await getFindingsWorkspace(
              activeOrganizationId,
            )

          if(active){
            setWorkspace(
              result,
            )
          }
        }
        catch{
          if(active){
            setWorkspace(
              null,
            )

            setSummaryError(
              "Unable to load the findings summary.",
            )
          }
        }
        finally{
          if(active){
            setSummaryLoading(
              false,
            )
          }
        }
      }

      void load()

      return ()=>{
        active=false
      }

    },
    [
      organizationId,
      refreshKey,
    ],
  )


  useEffect(
    ()=>{

      if(!organizationId){
        return
      }

      const activeOrganizationId=
        organizationId

      let active=true

      async function load(){
        setInventoryLoading(
          true,
        )

        setInventoryError(
          null,
        )

        try{
          const result=
            await getFindingInventory(
              activeOrganizationId,
              {
                search:
                  debouncedSearch ||
                  undefined,

                status:
                  status.trim() ||
                  undefined,

                severity:
                  severity.trim() ||
                  undefined,

                includeArchived,
                sortBy,
                sortDirection,
                page,
                pageSize,
              },
            )

          if(active){
            setInventory(
              result,
            )
          }
        }
        catch{
          if(active){
            setInventoryError(
              "Unable to load the finding inventory.",
            )
          }
        }
        finally{
          if(active){
            setInventoryLoading(
              false,
            )
          }
        }
      }

      void load()

      return ()=>{
        active=false
      }

    },
    [
      debouncedSearch,
      includeArchived,
      organizationId,
      page,
      pageSize,
      refreshKey,
      severity,
      sortBy,
      sortDirection,
      status,
    ],
  )


  const savedViewOptions=
    useMemo(
      ()=>
        findingViews.map(
          view=>({
            id:view.id,
            name:view.name,
          }),
        ),
      [],
    )


  function applyView(
    viewId:string,
  ){
    setSelectedViewId(
      viewId,
    )

    const view=
      findingViews.find(
        candidate =>
          candidate.id ===
          viewId,
      )

    setStatus(
      view?.status ??
      "",
    )

    setSeverity(
      view?.severity ??
      "",
    )

    setPage(
      1,
    )
  }


  function clearFilters(){
    setSearch("")
    setDebouncedSearch("")
    setStatus("")
    setSeverity("")
    setIncludeArchived(false)
    setSelectedViewId("")
    setPage(1)
  }


  function handleSort(
    field:string,
    direction:InventorySortDirection,
  ){
    if(
      field !== "reference" &&
      field !== "title" &&
      field !== "assessment" &&
      field !== "severity" &&
      field !== "status" &&
      field !== "created" &&
      field !== "updated"
    ){
      return
    }

    setSortBy(
      field,
    )

    setSortDirection(
      direction,
    )

    setPage(
      1,
    )
  }


  return (
    <WorkspaceBoundaryGuard>
      <EnterpriseWorkspaceLayout
        title="Findings / POA&M"
        description="Manage findings, risk posture, remediation, accepted risk, and related compliance activity."
      >
        <Stack spacing={2.5}>
          {
            !organizationId && (
              <Alert severity="info">
                Select an organization workspace to review findings.
              </Alert>
            )
          }

          {
            organizationId &&
            summaryLoading &&
            !workspace && (
              <Alert severity="info">
                Loading findings workspace.
              </Alert>
            )
          }

          {
            summaryError && (
              <Alert severity="error">
                {summaryError}
              </Alert>
            )
          }

          {
            workspace && (
              <FindingRiskSummaryCards
                summary={{
                  totalFindings:
                    workspace.totalFindings,

                  openFindings:
                    workspace.openFindings,

                  criticalFindings:
                    workspace.criticalFindings,

                  highRiskFindings:
                    workspace.highRiskFindings,

                  overdueRemediations:
                    workspace.overdueRemediations,

                  acceptedRiskItems:
                    workspace.acceptedRiskItems,
                }}
              />
            )
          }

          {
            organizationId && (
              <Card variant="outlined">
                <CardContent>
                  <Stack spacing={2}>
                    <Stack
                      direction={{
                        xs:"column",
                        lg:"row",
                      }}
                      spacing={1.5}
                      sx={{
                        justifyContent:"space-between",
                      }}
                    >
                      <Stack spacing={0.25}>
                        <Typography variant="h6">
                          Finding Portfolio
                        </Typography>

                        <Typography
                          color="text.secondary"
                          variant="body2"
                        >
                          Search and manage findings across assessments in the active organization.
                        </Typography>
                      </Stack>

                      <WorkspaceSavedViewSelector
                        views={savedViewOptions}
                        value={selectedViewId}
                        onChange={applyView}
                      />
                    </Stack>

                    <WorkspaceSearchToolbar
                      search={search}
                      onSearch={
                        value=>{
                          setSearch(
                            value,
                          )

                          setPage(
                            1,
                          )
                        }
                      }
                      placeholder="Search finding, reference, assessment, type, status, or severity"
                      onRefresh={
                        ()=>{
                          setRefreshKey(
                            value =>
                              value+1,
                          )
                        }
                      }
                    />

                    <Stack
                      direction={{
                        xs:"column",
                        md:"row",
                      }}
                      spacing={1.5}
                      sx={{
                        alignItems:{
                          xs:"stretch",
                          md:"center",
                        },
                      }}
                    >
                      <TextField
                        size="small"
                        label="Status"
                        value={status}
                        onChange={
                          event=>{
                            setStatus(
                              event.target.value,
                            )

                            setSelectedViewId("")
                            setPage(1)
                          }
                        }
                        placeholder="Lifecycle state"
                        sx={{
                          minWidth:180,
                        }}
                      />

                      <TextField
                        size="small"
                        label="Severity"
                        value={severity}
                        onChange={
                          event=>{
                            setSeverity(
                              event.target.value,
                            )

                            setSelectedViewId("")
                            setPage(1)
                          }
                        }
                        placeholder="Critical, High, Medium..."
                        sx={{
                          minWidth:180,
                        }}
                      />

                      <FormControlLabel
                        control={
                          <Checkbox
                            checked={includeArchived}
                            onChange={
                              event=>{
                                setIncludeArchived(
                                  event.target.checked,
                                )

                                setPage(
                                  1,
                                )
                              }
                            }
                          />
                        }
                        label="Include archived"
                      />

                      {
                        hasFilters && (
                          <Button
                            variant="text"
                            onClick={clearFilters}
                          >
                            Clear Filters
                          </Button>
                        )
                      }
                    </Stack>

                    {
                      inventoryError && (
                        <Alert
                          severity="error"
                          action={
                            <Button
                              color="inherit"
                              size="small"
                              onClick={
                                ()=>{
                                  setRefreshKey(
                                    value =>
                                      value+1,
                                  )
                                }
                              }
                            >
                              Retry
                            </Button>
                          }
                        >
                          {inventoryError}
                        </Alert>
                      )
                    }

                    {
                      inventoryLoading && (
                        <Alert severity="info">
                          Loading finding inventory.
                        </Alert>
                      )
                    }

                    <InteractiveWorkspaceTable<FindingInventoryItem>
                      columns={findingColumns}
                      rows={
                        inventory?.items ??
                        []
                      }
                      sortField={sortBy}
                      sortDirection={sortDirection}
                      onSort={handleSort}
                      onSelect={
                        findingId=>
                          navigate(
                            `/findings/${findingId}`,
                          )
                      }
                      emptyMessage={
                        hasFilters
                          ? "No findings match the current filters."
                          : "No findings are available for this organization."
                      }
                    />

                    <TablePagination
                      component="div"
                      count={
                        inventory?.totalCount ??
                        0
                      }
                      page={
                        Math.max(
                          page-1,
                          0,
                        )
                      }
                      rowsPerPage={pageSize}
                      rowsPerPageOptions={[
                        25,
                        50,
                        100,
                        200,
                      ]}
                      onPageChange={
                        (_event,newPage)=>{
                          setPage(
                            newPage+1,
                          )
                        }
                      }
                      onRowsPerPageChange={
                        event=>{
                          setPageSize(
                            Number(
                              event.target.value,
                            ),
                          )

                          setPage(
                            1,
                          )
                        }
                      }
                    />
                  </Stack>
                </CardContent>
              </Card>
            )
          }
        </Stack>
      </EnterpriseWorkspaceLayout>
    </WorkspaceBoundaryGuard>
  )
}