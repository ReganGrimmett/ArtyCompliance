import {
  useEffect,
  useMemo,
  useState,
} from "react"

import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  FormControl,
  FormControlLabel,
  InputLabel,
  MenuItem,
  Select,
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
  getEvidenceInventory,
  getEvidenceWorkspace,
  type EvidenceFreshness,
  type EvidenceInventoryItem,
  type EvidenceInventoryResponse,
  type EvidenceInventorySort,
  type EvidenceWorkspaceReadModel,
  type InventorySortDirection,
} from "../../../../services/api/evidenceWorkspace"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"
import WorkspaceBoundaryGuard from "../../../shared/enterprise/components/WorkspaceBoundaryGuard"
import WorkspaceSavedViewSelector from "../../../shared/enterprise/components/WorkspaceSavedViewSelector"
import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"

import type {
  WorkspaceTableColumn,
} from "../../../shared/enterprise/models/workspaceTableModel"


type MetricCardProps = {
  label:string
  value:string|number
}


type EvidenceViewPreset = {
  id:string
  name:string
  freshness?:EvidenceFreshness
}


const evidenceViews:
EvidenceViewPreset[] =
[
  {
    id:"stale",
    name:"Stale Evidence",
    freshness:"stale",
  },
  {
    id:"expired",
    name:"Expired Evidence",
    freshness:"expired",
  },
  {
    id:"fresh",
    name:"Fresh Evidence",
    freshness:"fresh",
  },
  {
    id:"unknown",
    name:"Unknown Freshness",
    freshness:"unknown",
  },
]


function MetricCard({
  label,
  value,
}:MetricCardProps){
  return (
    <Card variant="outlined">
      <CardContent>
        <Typography
          variant="caption"
          color="text.secondary"
        >
          {label}
        </Typography>

        <Typography
          variant="h5"
          sx={{
            mt:0.5,
          }}
        >
          {value}
        </Typography>
      </CardContent>
    </Card>
  )
}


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


const evidenceColumns:
WorkspaceTableColumn<EvidenceInventoryItem>[] =
[
  {
    field:"name",
    label:"Evidence",
    sortable:true,
    width:220,
    getValue:row=>row.name,
  },
  {
    field:"assessment",
    label:"Assessment",
    sortable:true,
    width:200,
    getValue:row=>row.assessmentName,
  },
  {
    field:"status",
    label:"Status",
    sortable:true,
    width:130,
    getValue:row=>row.status,
  },
  {
    field:"freshness",
    label:"Freshness",
    sortable:false,
    width:120,
    getValue:row=>row.freshnessState,
  },
  {
    field:"version",
    label:"Version",
    sortable:false,
    width:90,
    getValue:row=>row.versionNumber ?? "",
    renderCell:row=>
      row.versionNumber === null
        ? "—"
        : `v${row.versionNumber}`,
  },
  {
    field:"file",
    label:"File",
    sortable:false,
    width:220,
    getValue:row=>row.fileName ?? "",
    renderCell:row=>row.fileName ?? "—",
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
  {
    field:"expires",
    label:"Expires",
    sortable:true,
    width:130,
    getValue:row=>row.expiresAtUtc ?? "",
    renderCell:row=>
      formatDate(
        row.expiresAtUtc,
      ),
  },
]


export default function EvidenceWorkspaceExperience(){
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
    useState<EvidenceWorkspaceReadModel|null>(
      null,
    )

  const [
    inventory,
    setInventory,
  ]=
    useState<EvidenceInventoryResponse|null>(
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
    freshness,
    setFreshness,
  ]=
    useState<EvidenceFreshness|"">(
      "",
    )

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
    useState<EvidenceInventorySort>(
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
      freshness ||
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
            await getEvidenceWorkspace(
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
              "Unable to load the evidence summary.",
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
            await getEvidenceInventory(
              activeOrganizationId,
              {
                search:
                  debouncedSearch ||
                  undefined,

                status:
                  status.trim() ||
                  undefined,

                freshness:
                  freshness ||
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
              "Unable to load the evidence inventory.",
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
      freshness,
      includeArchived,
      organizationId,
      page,
      pageSize,
      refreshKey,
      sortBy,
      sortDirection,
      status,
    ],
  )


  const savedViewOptions=
    useMemo(
      ()=>
        evidenceViews.map(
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
      evidenceViews.find(
        candidate =>
          candidate.id ===
          viewId,
      )

    setFreshness(
      view?.freshness ??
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
    setFreshness("")
    setIncludeArchived(false)
    setSelectedViewId("")
    setPage(1)
  }


  function handleSort(
    field:string,
    direction:InventorySortDirection,
  ){
    if(
      field !== "name" &&
      field !== "assessment" &&
      field !== "status" &&
      field !== "created" &&
      field !== "updated" &&
      field !== "expires"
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
        title="Evidence"
        description="Organization evidence health, collection coverage, freshness, and review posture."
      >
        <Stack spacing={2.5}>
          {
            !organizationId && (
              <Alert severity="info">
                Select an organization workspace to review evidence.
              </Alert>
            )
          }

          {
            organizationId &&
            summaryLoading &&
            !workspace && (
              <Alert severity="info">
                Loading evidence workspace.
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
              <Box
                sx={{
                  display:"grid",
                  gridTemplateColumns:{
                    xs:"1fr",
                    sm:"repeat(2,minmax(0,1fr))",
                    lg:"repeat(3,minmax(0,1fr))",
                    xl:"repeat(5,minmax(0,1fr))",
                  },
                  gap:2,
                }}
              >
                <MetricCard
                  label="EVIDENCE HEALTH"
                  value={`${workspace.evidenceHealthPercent}%`}
                />

                <MetricCard
                  label="TOTAL EVIDENCE"
                  value={workspace.totalEvidenceItems}
                />

                <MetricCard
                  label="APPROVED"
                  value={workspace.approvedEvidenceItems}
                />

                <MetricCard
                  label="PENDING REVIEW"
                  value={workspace.pendingReviewItems}
                />

                <MetricCard
                  label="MISSING"
                  value={workspace.missingEvidenceItems}
                />
              </Box>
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
                          Evidence Portfolio
                        </Typography>

                        <Typography
                          color="text.secondary"
                          variant="body2"
                        >
                          Search and review evidence across assessments in the active organization.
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
                      placeholder="Search evidence, file, assessment, or status"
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

                            setPage(
                              1,
                            )
                          }
                        }
                        placeholder="Lifecycle status"
                        sx={{
                          minWidth:180,
                        }}
                      />

                      <FormControl
                        size="small"
                        sx={{
                          minWidth:180,
                        }}
                      >
                        <InputLabel id="evidence-freshness-label">
                          Freshness
                        </InputLabel>

                        <Select
                          labelId="evidence-freshness-label"
                          label="Freshness"
                          value={freshness}
                          onChange={
                            event=>{
                              setFreshness(
                                event.target.value as
                                  EvidenceFreshness |
                                  "",
                              )

                              setSelectedViewId("")
                              setPage(1)
                            }
                          }
                        >
                          <MenuItem value="">
                            All freshness states
                          </MenuItem>

                          <MenuItem value="fresh">
                            Fresh
                          </MenuItem>

                          <MenuItem value="stale">
                            Stale
                          </MenuItem>

                          <MenuItem value="expired">
                            Expired
                          </MenuItem>

                          <MenuItem value="unknown">
                            Unknown
                          </MenuItem>
                        </Select>
                      </FormControl>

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
                          Loading evidence inventory.
                        </Alert>
                      )
                    }

                    <InteractiveWorkspaceTable<EvidenceInventoryItem>
                      columns={evidenceColumns}
                      rows={
                        inventory?.items ??
                        []
                      }
                      sortField={sortBy}
                      sortDirection={sortDirection}
                      onSort={handleSort}
                      onSelect={
                        evidenceId=>{
                          const item=
                            inventory?.items.find(
                              candidate =>
                                candidate.id ===
                                evidenceId,
                            )

                          if(!item){
                            return
                          }

                          navigate(
                            `/assessments/${item.assessmentId}/evidence`,
                          )
                        }
                      }
                      emptyMessage={
                        hasFilters
                          ? "No evidence matches the current filters."
                          : "No evidence is available for this organization."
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