import DashboardWidgetGrid from "./DashboardWidgetGrid"


export default function RoleDashboard(
props:{
role:string
}
){

return (

<DashboardWidgetGrid
role={props.role}
/>

)

}
