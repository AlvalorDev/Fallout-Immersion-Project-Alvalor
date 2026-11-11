# FIP research tree design principles

## Graph readability

The final FIP research tree should avoid long prerequisite lines that cross several ages or unrelated branches. A gameplay dependency does not automatically need to be represented as a long visual graph edge.

## Later workstation variants

A later workstation variant belongs to a local technology node in the age where that variant becomes relevant. Its unlock should be shown on that later node.

Example: an `Electric Butcher Table` node in a later age should not create a long visible prerequisite line back to the early `Butcher Spot` node. The later node may have no unconditional unlock. When both the later node and the relevant butchery knowledge are researched, the later node conditionally unlocks the electric table.

This direction matters for presentation: the conditional unlock is displayed on the later technology that the player is currently evaluating, rather than being hidden as a future side effect on an old technology elsewhere in the graph.

## Conditional unlock rules

- Empty central nodes are acceptable when their conditional unlocks and conditions are clearly visible.
- Conditional unlocks must still enforce every intended gameplay dependency even when no long graph edge is drawn.
- The exact XML/code mechanism is to be selected during implementation; this document records the design rule, not a completed research-tree assignment.
- Ages, workstation assignments, recipe distribution, and orbit nodes remain undecided until the relevant data groups are reviewed.