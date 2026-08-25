export interface WorkspaceSummaryCard {

label:string

value:string

}


export default function WorkspaceSummaryCards(
props:{
cards:WorkspaceSummaryCard[]
}
){

return (

<div>

{
props.cards.map(
card =>
<section key={card.label}>

<strong>
{card.value}
</strong>

<div>
{card.label}
</div>

</section>
)
}

</div>

)

}
