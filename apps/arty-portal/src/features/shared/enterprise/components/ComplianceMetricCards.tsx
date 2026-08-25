import WorkspaceSummaryCards from "./WorkspaceSummaryCards"

export default function ComplianceMetricCards(
props:{
metrics:{
label:string
value:string
}[]
}
){

return (

<WorkspaceSummaryCards
cards={props.metrics}
/>

)

}
