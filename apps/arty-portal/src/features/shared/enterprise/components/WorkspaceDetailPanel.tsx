export default function WorkspaceDetailPanel(
props:{
title:string
details:string
}
){

return (

<section>

<h2>
{props.title}
</h2>

<p>
{props.details}
</p>

</section>

)

}
