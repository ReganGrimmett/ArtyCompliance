import {
dashboardWidgets
} from "../models/dashboardWidgetRegistry"


export default function DashboardWidgetGrid(
props:{
role:string
}
){

return (

<section>

{
dashboardWidgets
.filter(
widget =>
widget.roles.includes(props.role)
)
.map(
widget =>
<div key={widget.id}>

<h3>
{widget.title}
</h3>

</div>
)
}

</section>

)

}
