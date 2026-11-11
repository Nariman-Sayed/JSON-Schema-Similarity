# Overall Feature Comparison Report


## Results Across Experiments

| Comparison | Shared / Union | Similarity | Main observed difference |
|---|---:|---:|---|
| `person-a` vs. `person-property-order` | 24 / 24 | 100.00% | Property order does not change the measured feature set. |
| `person-a` vs. `person-identical-copy` | 24 / 24 | 100.00% | Identical feature sets. |
| `person-a` vs. `person-age-minimum-18` | 24 / 25 | 96.00% | One added `minimum=18` constraint. |
| `nested-profile-a` vs. `nested-profile-b` | 30 / 31 | 96.77% | `optional:contact` appears only in `nested-profile-a`. |
| `address-inline` vs. `address-ref` | 22 / 26 | 84.62% | The `address` relationship is represented differently. |
| `person-a` vs. `person-email-added` | 24 / 29 | 82.76% | Five email-related features are added, including the format constraint. |
| `person-a` vs. `person-fullname-renamed` | 20 / 28 | 71.43% | `name` features are replaced by `fullName` features. |
| `person-a` vs. `person-age-number` | 19 / 28 | 67.86% | `age` changes from integer to number, changing type-related features. |
| `person-a` vs. `person-age-removed` | 16 / 24 | 66.67% | The age property and its associated features are removed. |

## Main Findings

### Changes with no measured feature impact

The property-order comparison and identical-copy comparison both have
100% similarity. This indicates that the feature representation is
insensitive to property ordering and produces the same result for the
identical copy.

### Small constraint or optionality changes

Adding `minimum=18` to the age property yields 96.00% similarity because
the reported difference is a single constraint feature. The nested-profile
comparison yields 96.77% similarity; its only reported difference is the
`optional:contact` feature.

### Property and representation changes

Adding email yields 82.76% similarity, while renaming `name` to `fullName`
yields 71.43%. The rename changes the property-name features even though the
comparison shows the corresponding property-edge type remains a string.
The inline-versus-reference address comparison scores 84.62%, reflecting
differences in how the `address` relationship is represented.

### More substantial structural changes

Removing `age` yields the lowest score, 66.67%, because multiple features
associated with that property disappear. Changing the age type from integer
to number scores 67.86%; the results show differences in node, edge,
reference, and property-edge type features, as well as the integer-specific
`divisibleBy=1` constraint.

## Conclusion

Across these experiments, the measured feature set behaves consistently
with the kinds of changes made: property ordering and identical copies
preserve all features; adding one constraint or changing one optionality
marker has little impact; and removing, renaming, or changing the type of a
property affects more features and lowers similarity. The results therefore
support using the comparison as a way to identify structural differences
between schemas.

Interpret the score together with the listed feature differences. In
particular, a high score does not prove that schemas are behaviorally
equivalent, and a name change can reduce the score even when the value type
is unchanged.

## Source Files

- [`person-a_vs_person-property-order_comparison.md`](./person-a_vs_person-property-order_comparison.md)
- [`person-a_vs_person-identical-copy_comparison.md`](./person-a_vs_person-identical-copy_comparison.md)
- [`person-a_vs_person-fullname-renamed_comparison.md`](./person-a_vs_person-fullname-renamed_comparison.md)
- [`person-a_vs_person-email-added_comparison.md`](./person-a_vs_person-email-added_comparison.md)
- [`person-a_vs_person-age-removed_comparison.md`](./person-a_vs_person-age-removed_comparison.md)
- [`person-a_vs_person-age-number_comparison.md`](./person-a_vs_person-age-number_comparison.md)
- [`person-a_vs_person-age-minimum-18_comparison.md`](./person-a_vs_person-age-minimum-18_comparison.md)
- [`nested-profile-a_vs_nested-profile-b_comparison.md`](./nested-profile-a_vs_nested-profile-b_comparison.md)
- [`address-inline_vs_address-ref_comparison.md`](./address-inline_vs_address-ref_comparison.md)
