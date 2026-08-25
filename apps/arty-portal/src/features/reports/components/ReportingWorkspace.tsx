import ReportCatalog from "./ReportCatalog"

import AnalyticsWorkspace from "./AnalyticsWorkspace"

import AssessmentAnalyticsPanel from "./AssessmentAnalyticsPanel"

import EvidenceAnalyticsPanel from "./EvidenceAnalyticsPanel"

import FindingAnalyticsPanel from "./FindingAnalyticsPanel"

import ReportFilters from "./ReportFilters"

import SavedReports from "./SavedReports"

import ReportExportActions from "./ReportExportActions"


export default function ReportingWorkspace(){

return (

<section>

<ReportCatalog/>

<ReportFilters/>

<SavedReports/>

<AnalyticsWorkspace/>

<AssessmentAnalyticsPanel/>

<EvidenceAnalyticsPanel/>

<FindingAnalyticsPanel/>

<ReportExportActions/>

</section>

)

}
