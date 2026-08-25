export default function WorkspaceRelationshipSummary(
props:{
items:string[]
}
){

return (

<section>

<h2>
Related Compliance Objects
</h2>

{
props.items.map(
item =>
<div key={item}>
{item}
</div>
)
}

</section>

)

}
