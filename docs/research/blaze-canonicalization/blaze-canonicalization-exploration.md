# Blaze Canonicalization Exploration (Task 1)

> Initial Exploration findings (Task 1), not a final design.
> Legend: **[Observed]** = seen directly in tool output; **[Observed in source]** = read in the Blaze source code; **[Inferred]** / **[Hypothesis]** = not verified by a test.

## Summary

- `canonicalize` turns a schema into a flat graph: every subschema becomes a numbered entry in `definitions` (a node) and every `$ref` between entries is an edge.
- Rewrite rules first make implicit defaults explicit (for example `required: false`, `minLength: 0`), so schemas written differently can converge.
- Identical subschemas are merged into one node, using a Weisfeiler-Lehman-style refinement. Property order does not matter; property names do.
- Node numbers are not stable identifiers: they come from a depth-first walk with children in sorted key order, so renaming properties can renumber nodes.
- `required` is an edge label (it lives in a wrapper around the reference), not a node attribute.
- A missing `type` is expanded into a union of six branches, which changes the graph size a lot.
- Open questions remain about rule interactions (experiment 12) and what the output writer does at the end of `canonicalize.cc`.

## 1. What we investigated

What Blaze's canonicalizer (`contrib/canonicalize.cc`) produces for JSON Schema Draft 3 inputs, and whether the output could serve as a common representation for comparing schemas.

The tool takes one schema file, runs `sourcemeta::blaze::canonicalize(...)`, formats the result and prints it.

## 2. What we tried

Setup (WSL Ubuntu 22.04):

- Blaze commit used: `<fill in: output of git -C ~/blaze rev-parse HEAD>`.

- Cloned with `git clone --depth 1 --recursive --shallow-submodules` (full-history clone failed on a slow connection).
- Blaze requires CMake >= 3.24 (Ubuntu ships 3.22), so CMake was installed via `pip`.
- Blaze requires OpenSSL dev headers (`libssl-dev`).
- Default `gcc 11` failed (`-fstrict-flex-arrays`, `-Wbidi-chars` unsupported). `clang-18` + `libc++` failed (`std::from_chars` for `double` deleted). **`gcc-13` worked.**
- Build: `cmake -S . -B build -G Ninja -DCMAKE_BUILD_TYPE=Release -DBLAZE_CONTRIB=ON -DCMAKE_C_COMPILER=gcc-13 -DCMAKE_CXX_COMPILER=g++-13`, then `cmake --build build --target sourcemeta_blaze_contrib_canonicalize`.

Method: small Draft 3 schemas, changing one thing at a time, and comparing outputs with `diff`.

## 3. Examples / experiments

General shape of the output [Observed]: the root becomes `extends: [{"$ref": "#/definitions/0"}]` and every subschema becomes a numbered entry in `definitions`. The `$ref` links between entries are the edges. The files `schemas/NN-name.json` (original) and `schemas/NN-name.canonical.json` (output of `canonicalize`) are kept in the repo next to this document.

Reading guide: a *node* is one entry of `definitions`; an *edge* is a reference from a node to another node, labelled with the place where it sits (for example `properties.name`). `entry -> 0` is the root reference.

### 01-basic - Basic schema

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "name": {
      "type": "string",
      "required": true
    },
    "age": {
      "type": "integer",
      "minimum": 0
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"name":{"extends":[{"$ref":"#/definitions/3"}],"required":true},"age":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"integer","minimum":0,"divisibleBy":1},"3":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.name` -> 3 (required=true); `properties.age` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "integer", "minimum": 0, "divisibleBy": 1}` | none |
| 3 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- Implicit defaults become explicit: `required: false`, `patternProperties: {}`, `additionalProperties` (pointing to the empty node), `minLength: 0`, `divisibleBy: 1` (the rules responsible are listed in section 4).
- `required: true` stays on the property wrapper (an edge label), not inside the node.
- The empty schema `{}` is node 1 and is shared.

### 02-reordered - Same as 01, properties reordered

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "age": {
      "type": "integer",
      "minimum": 0
    },
    "name": {
      "type": "string",
      "required": true
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"age":{"extends":[{"$ref":"#/definitions/2"}],"required":false},"name":{"extends":[{"$ref":"#/definitions/3"}],"required":true}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"integer","minimum":0,"divisibleBy":1},"3":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.age` -> 2 (required=false); `properties.name` -> 3 (required=true); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "integer", "minimum": 0, "divisibleBy": 1}` | none |
| 3 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- Node numbers and node contents are identical to 01; only the textual order of the properties inside node 0 follows the source order.
- Implication: property order is not normalized in the text, but the graph is the same.

### 03-renamed - Renamed properties (title, years)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "title": {
      "type": "string",
      "required": true
    },
    "years": {
      "type": "integer",
      "minimum": 0
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"title":{"extends":[{"$ref":"#/definitions/2"}],"required":true},"years":{"extends":[{"$ref":"#/definitions/3"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"string","minLength":0},"3":{"type":"integer","minimum":0,"divisibleBy":1}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.title` -> 2 (required=true); `properties.years` -> 3 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "string", "minLength": 0}` | none |
| 3 | `{"type": "integer", "minimum": 0, "divisibleBy": 1}` | none |

Entry point: root -> 0

Observations [Observed]:

- Names change in the text and the node numbers swap compared with 01: the string is now node 2 and the integer node 3.
- Explained by the numbering rule: depth-first walk with properties read in sorted key order, and `title` < `years`.

### 04-renamed-flipped - Renamed so the string name sorts last (zname, age)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "zname": {
      "type": "string",
      "required": true
    },
    "age": {
      "type": "integer",
      "minimum": 0
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"zname":{"extends":[{"$ref":"#/definitions/3"}],"required":true},"age":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"integer","minimum":0,"divisibleBy":1},"3":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.zname` -> 3 (required=true); `properties.age` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "integer", "minimum": 0, "divisibleBy": 1}` | none |
| 3 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- `age` (integer) is node 2 and `zname` (string) is node 3, the same numbers as in 01.
- Consistent with the sorted-key walk (`age` < `zname`). Our earlier reading of this experiment as a refutation of the alphabetical hypothesis was wrong.

### 05-with-ref - `$ref` used twice

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "home": {
      "$ref": "#/definitions/address"
    },
    "work": {
      "$ref": "#/definitions/address"
    }
  },
  "definitions": {
    "address": {
      "type": "object",
      "properties": {
        "city": {
          "type": "string"
        }
      }
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"home":{"$ref":"#/definitions/2"},"work":{"$ref":"#/definitions/2"}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"object","properties":{"city":{"extends":[{"$ref":"#/definitions/3"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"3":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.home` -> 2; `properties.work` -> 2; `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "object"}` | `properties.city` -> 3 (required=false); `additionalProperties` -> 1 |
| 3 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- `home` and `work` point to the same node 2: the shared shape is one node with two incoming edges.
- The edges are bare `$ref`s with no `required` wrapper, because a property schema that is a `$ref` does not get `required: false` (rule `required_property_implicit`).

### 06-inline - Same as 05 but inline (no `$ref`)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "home": {
      "type": "object",
      "properties": {
        "city": {
          "type": "string"
        }
      }
    },
    "work": {
      "type": "object",
      "properties": {
        "city": {
          "type": "string"
        }
      }
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"home":{"extends":[{"$ref":"#/definitions/2"}],"required":false},"work":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"object","properties":{"city":{"extends":[{"$ref":"#/definitions/3"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"3":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.home` -> 2 (required=false); `properties.work` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "object"}` | `properties.city` -> 3 (required=false); `additionalProperties` -> 1 |
| 3 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- Nodes 1-3 are identical to 05 and node 0 differs only in the edge form: identical inline subschemas are merged into one node, like the shared `$ref`.
- The only difference from 05 is the edge form: here each property edge is wrapped as `extends: [$ref]` with `required: false`.

### 07-nested - Deeper nesting (user.address.city)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "user": {
      "type": "object",
      "properties": {
        "address": {
          "type": "object",
          "properties": {
            "city": {
              "type": "string"
            }
          }
        }
      }
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"user":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"object","properties":{"address":{"extends":[{"$ref":"#/definitions/3"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"3":{"type":"object","properties":{"city":{"extends":[{"$ref":"#/definitions/4"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"4":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.user` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "object"}` | `properties.address` -> 3 (required=false); `additionalProperties` -> 1 |
| 3 | `{"type": "object"}` | `properties.city` -> 4 (required=false); `additionalProperties` -> 1 |
| 4 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- One node per nesting level, chained 0 -> 2 -> 3 -> 4. Node 1 is the shared empty node.
- Numbers follow the depth-first walk from the root.

### 08-constraints - Constraints (enum, pattern, maxLength)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "status": {
      "type": "string",
      "enum": [
        "active",
        "inactive"
      ]
    },
    "code": {
      "type": "string",
      "pattern": "^[A-Z]{3}$",
      "maxLength": 3
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"status":{"extends":[{"$ref":"#/definitions/3"}],"required":false},"code":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"string","pattern":"^[A-Z]{3}$","maxLength":3,"minLength":0},"3":{"enum":["active","inactive"]}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.status` -> 3 (required=false); `properties.code` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "string", "pattern": "^[A-Z]{3}$", "maxLength": 3, "minLength": 0}` | none |
| 3 | `{"enum": ["active", "inactive"]}` | none |

Entry point: root -> 0

Observations [Observed]:

- `pattern` and `maxLength` are kept and `minLength: 0` is added to `code`.
- For `status`, `type: string` is gone and only the `enum` remains (rule `enum_with_type`, which erases `type` when every enum value has that type).
- `code` is node 2 and `status` node 3 (sorted key order).

### 09-unrelated - Unrelated schema (array of non-negative numbers)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "array",
  "items": {
    "type": "number",
    "minimum": 0
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"array","minItems":0,"uniqueItems":false,"items":{"$ref":"#/definitions/1"}},"1":{"type":"number","minimum":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "array", "minItems": 0, "uniqueItems": false}` | `items` -> 1 |
| 1 | `{"type": "number", "minimum": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- The array node gets `minItems: 0` and `uniqueItems: false`; the structure is clearly different from 01-08 (array, one edge).
- `number` gets no `divisibleBy` (that default exists only for `integer`).

### 10-empty-property - Empty property schema

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "x": {},
    "y": {
      "type": "string"
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"x":{"$ref":"#/definitions/1"},"y":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.x` -> 1; `properties.y` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- `x` is a bare reference to node 1 (the empty node, also used by `additionalProperties`) and gets no `required: false`.
- `y` is wrapped with `required: false` as usual.

### 11-no-type - Parent without `type`

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "properties": {
    "y": {
      "type": "string"
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":[{"$ref":"#/definitions/1"},{"$ref":"#/definitions/2"},{"$ref":"#/definitions/3"},{"$ref":"#/definitions/6"},{"$ref":"#/definitions/5"},{"$ref":"#/definitions/7"}]},"1":{"enum":[null]},"2":{"enum":[false,true]},"3":{"type":"object","properties":{"y":{"extends":[{"$ref":"#/definitions/5"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/4"}},"4":{},"5":{"type":"string","minLength":0},"6":{"type":"array","minItems":0,"uniqueItems":false,"items":{"$ref":"#/definitions/4"}},"7":{"type":"number"}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{}` | `type[0]` -> 1; `type[1]` -> 2; `type[2]` -> 3; `type[3]` -> 6; `type[4]` -> 5; `type[5]` -> 7 |
| 1 | `{"enum": [null]}` | none |
| 2 | `{"enum": [false, true]}` | none |
| 3 | `{"type": "object"}` | `properties.y` -> 5 (required=false); `additionalProperties` -> 4 |
| 4 | `{}` | none |
| 5 | `{"type": "string", "minLength": 0}` | none |
| 6 | `{"type": "array", "minItems": 0, "uniqueItems": false}` | `items` -> 4 |
| 7 | `{"type": "number"}` | none |

Entry point: root -> 0

Observations [Observed]:

- The missing `type` is expanded into a union of six branches: `enum [null]`, `enum [false, true]`, an object branch (holding `y`), an array branch, a string branch and `{type: number}`.
- The string branch and the target of `y` are the same node (merged). The graph has 8 nodes instead of 4.

### 12-enum-mismatch - `enum` values not matching `type`

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "s": {
      "type": "string",
      "enum": [
        "a",
        1
      ]
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"s":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"extends":[{"$ref":"#/definitions/3"},{"$ref":"#/definitions/10"}]},"3":{"type":[{"$ref":"#/definitions/4"},{"$ref":"#/definitions/5"},{"$ref":"#/definitions/6"},{"$ref":"#/definitions/7"},{"$ref":"#/definitions/8"},{"$ref":"#/definitions/9"}]},"4":{"enum":[null]},"5":{"enum":[false,true]},"6":{"type":"object","properties":{},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"7":{"type":"array","minItems":0,"uniqueItems":false,"items":{"$ref":"#/definitions/1"}},"8":{"type":"string","minLength":0},"9":{"type":"number"},"10":{"enum":["a"]}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.s` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{}` | `extends[0]` -> 3; `extends[1]` -> 10 |
| 3 | `{}` | `type[0]` -> 4; `type[1]` -> 5; `type[2]` -> 6; `type[3]` -> 7; `type[4]` -> 8; `type[5]` -> 9 |
| 4 | `{"enum": [null]}` | none |
| 5 | `{"enum": [false, true]}` | none |
| 6 | `{"type": "object"}` | `additionalProperties` -> 1 |
| 7 | `{"type": "array", "minItems": 0, "uniqueItems": false}` | `items` -> 1 |
| 8 | `{"type": "string", "minLength": 0}` | none |
| 9 | `{"type": "number"}` | none |
| 10 | `{"enum": ["a"]}` | none |

Entry point: root -> 0

Observations [Observed]:

- The value `1` is removed from the enum, `type: string` is gone, and an "any type" union appears next to `enum: ["a"]`.
- Compare with 08, where all enum values were strings and only the `enum` node remained. We do not know which rules interact here (open question).

### 13-recursive - Recursive `$ref`

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "child": {
      "$ref": "#"
    },
    "v": {
      "type": "integer"
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"child":{"$ref":"#/definitions/0"},"v":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"integer","divisibleBy":1}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.child` -> 0; `properties.v` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "integer", "divisibleBy": 1}` | none |

Entry point: root -> 0

Observations [Observed]:

- `child` is a bare reference to node 0, the root object, so the graph contains a cycle (0 -> 0).
- `v` is wrapped with `required: false` as usual.

### 14-pattern - `patternProperties`

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "patternProperties": {
    "^x_": {
      "type": "string"
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{},"patternProperties":{"^x_":{"$ref":"#/definitions/2"}},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"string","minLength":0}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `patternProperties.^x_` -> 2; `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "string", "minLength": 0}` | none |

Entry point: root -> 0

Observations [Observed]:

- The pattern maps to a bare reference to the string node, with no `required` wrapper (`required` only applies under `properties`).
- `properties: {}` is added.

### 15-extends - `extends`

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "a": {
      "type": "string"
    }
  },
  "extends": {
    "properties": {
      "b": {
        "type": "integer"
      }
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"extends":[{"$ref":"#/definitions/1"},{"$ref":"#/definitions/10"}]},"1":{"type":[{"$ref":"#/definitions/2"},{"$ref":"#/definitions/3"},{"$ref":"#/definitions/4"},{"$ref":"#/definitions/7"},{"$ref":"#/definitions/8"},{"$ref":"#/definitions/9"}]},"2":{"enum":[null]},"3":{"enum":[false,true]},"4":{"type":"object","properties":{"b":{"extends":[{"$ref":"#/definitions/6"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/5"}},"5":{},"6":{"type":"integer","divisibleBy":1},"7":{"type":"array","minItems":0,"uniqueItems":false,"items":{"$ref":"#/definitions/5"}},"8":{"type":"string","minLength":0},"9":{"type":"number"},"10":{"type":"object","properties":{"a":{"extends":[{"$ref":"#/definitions/8"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/5"}}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{}` | `extends[0]` -> 1; `extends[1]` -> 10 |
| 1 | `{}` | `type[0]` -> 2; `type[1]` -> 3; `type[2]` -> 4; `type[3]` -> 7; `type[4]` -> 8; `type[5]` -> 9 |
| 2 | `{"enum": [null]}` | none |
| 3 | `{"enum": [false, true]}` | none |
| 4 | `{"type": "object"}` | `properties.b` -> 6 (required=false); `additionalProperties` -> 5 |
| 5 | `{}` | none |
| 6 | `{"type": "integer", "divisibleBy": 1}` | none |
| 7 | `{"type": "array", "minItems": 0, "uniqueItems": false}` | `items` -> 5 |
| 8 | `{"type": "string", "minLength": 0}` | none |
| 9 | `{"type": "number"}` | none |
| 10 | `{"type": "object"}` | `properties.a` -> 8 (required=false); `additionalProperties` -> 5 |

Entry point: root -> 0

Observations [Observed]:

- The root becomes `extends: [<union node>, <object node with a>]`.
- The extended schema has no `type`, so it is expanded into a union whose object branch holds `b`.

### 16a-integer - Property `n` of type integer

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "n": {
      "type": "integer"
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"n":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"integer","divisibleBy":1}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.n` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "integer", "divisibleBy": 1}` | none |

Entry point: root -> 0

Observations [Observed]:

- Reference for the next experiment.

### 16b-number - Property `n` of type number (compare with 16a)

Original:

```json
{
  "$schema": "http://json-schema.org/draft-03/schema#",
  "type": "object",
  "properties": {
    "n": {
      "type": "number"
    }
  }
}
```

Canonicalized (`definitions` only, compact):

```json
{"0":{"type":"object","properties":{"n":{"extends":[{"$ref":"#/definitions/2"}],"required":false}},"patternProperties":{},"additionalProperties":{"$ref":"#/definitions/1"}},"1":{},"2":{"type":"number"}}
```

Nodes and edges:

| Node | Content (without edges) | Outgoing edges |
|---|---|---|
| 0 | `{"type": "object"}` | `properties.n` -> 2 (required=false); `additionalProperties` -> 1 |
| 1 | `{}` | none |
| 2 | `{"type": "number"}` | none |

Entry point: root -> 0

Observations [Observed]:

- Identical graph to 16a except one leaf node: `{type: integer, divisibleBy: 1}` vs `{type: number}`.
- A useful example of a small difference: only one node changes.

### Idempotence

Canonicalizing the output of 01 a second time gives byte-identical output. [Observed]


## 4. What we learned

### Pipeline overview [Observed in source, partly]

1. **Rewrite rules** (`src/canonicalizer/rules/`) run on the schema first: they make implicit defaults explicit, remove redundant keywords and expand a missing `type`.
2. **Choose nodes and replace children by references**: each chosen subschema becomes an entry; its children are replaced by `$ref` edges (`link` adds the `required` wrapper). The code that picks the nodes (around lines 500-700) was not read in detail.
3. **Collapse** entries whose whole body is just an internal reference; references are redirected to the target.
4. **Merge** equivalent entries by iterative refinement (see below).
5. **Number** the entries by a depth-first walk from the entry point, children in sorted key order, and rewrite every reference with the new numbers.
6. **Clean up and write**: duplicate entries in `type`, `extends` and `disallow` are removed and the entries are written in number order. The CLI then formats and prints the result.

### What is preserved, added, changed and removed

| | Details |
|---|---|
| Preserved | the `type`, constraints such as `minimum`, `maxLength`, `pattern`, `enum` values, property names, the `required` value, the nesting as edges, sharing as shared nodes, recursion as cycles |
| Added (made explicit) | `required: false`, `minLength: 0`, `divisibleBy: 1` (integer), `minItems: 0`, `uniqueItems: false`, `patternProperties: {}`, `properties: {}`, `additionalProperties`, and the union of types when `type` is missing |
| Changed | nesting becomes a flat `definitions` map with numbered keys; node numbers; edge form (`$ref` or `extends` wrapper); `enum` values that do not match the `type` are dropped (experiment 12) |
| Removed | `type` next to an `enum` that implies it; keywords next to a `$ref` (Draft 3); `required` from the node body (moved to the edge); the names given to `definitions` entries in the source (for example `address` in 05); the difference between `$ref` and inline; the number of times an identical subschema was written; any link back to the original location (not present in the output) |

### Details

- Subschemas become numbered nodes; `$ref` entries are the edges.
- Defaults are made explicit, so schemas written differently but meaning the same can converge.
- Identical subschemas are merged into one node (05/06).
- Constraints such as `minimum`, `pattern`, `maxLength`, `enum` survive.
- Some information is added (defaults) and some may be removed (`type` next to `enum`).

From reading `src/canonicalizer/canonicalize.cc` (lines ~700-850) [Observed in source]:
- Each chosen node's body has its children replaced by `$ref` links, and `$schema`, `required` and `definitions` are erased from the body (~lines 739-743).
- An entry whose body is only a reference is "collapsed": every reference to it is redirected to what it referenced, and the entry is removed (~754-817).
- Entries that "say the same thing" are merged into one node. Concretely (code after line 850):
  1. Each entry gets a "skeleton": its body with every internal `$ref` value blanked. Property names and constraints stay; the reference targets do not. Entries with identical skeletons start in the same class.
  2. Repeatedly, each entry's signature is its own class plus the classes of the entries it references, in reference order. Entries with different signatures are split into different classes.
  3. This repeats until the classes stop changing. Entries in the same class become one node.
  This is why every empty schema ends up as the single node `1`.
- Because property names stay in the skeleton, they are part of node identity. [Inferred from the skeleton code; not tested directly yet.]
- After merging, duplicate entries in `type`, `extends` and `disallow` arrays are removed. A comment says rewrite rules also run before this graph stage; the ones relevant to our experiments are listed below.
- `required` is not kept inside the node. In `link` (line 669) a reference to a node is a bare `{"$ref": "#/definitions/N"}`, except when the property schema carries a `required` marker and sits directly under `properties`: then it is wrapped as `{"required": ..., "extends": [{"$ref": ...}]}`. The code comment explains why: Draft 3 ignores the siblings of a `$ref`, so `required` can neither travel into the entry nor sit next to the reference. Under `items` or `additionalProperties` the marker is dropped. [Observed in source] So `required` behaves like a label on the edge from parent to property, not an attribute of the node.
- Explanation of 05 vs 06: the wrapper appears only when a `required` marker exists. In 06 the property schema is an object schema that has `required: false` (added explicitly, as in 01); in 05 the property is itself a `$ref`, which apparently gets no marker, so the reference stays bare. [Hypothesis: that the earlier rules do not add `required: false` to a `$ref` schema is not verified.]
- A body consisting only of a reference (`{"$ref": ...}` or `{"extends": [{"$ref": ...}]}`, with exactly one member) is an edge, and it is collapsed when the reference is internal, i.e. starts with `#` (`edge_reference`, `is_edge`, lines 381-420). The `required` wrapper has two members, so it is not collapsed. [Observed in source]
- `reference_slots` lists where references can appear: values of `properties`, `patternProperties`, `dependencies`; `additionalProperties`, `additionalItems`; and `items`, `type`, `extends`, `disallow` (schemas can appear inside those arrays). A `$ref` inside an `enum` or `default` value is treated as plain data, not a reference. [Observed in source]

Rewrite rules that run before the graph stage (`src/canonicalizer/rules/` has 131 rule files, many for other drafts; we read only the ones that explain our experiments). [Observed in source, GitHub head at the time of writing]

| What we saw | Rule that does it |
|---|---|
| `required: false` added to a property | `required_property_implicit`: in a Draft 3 schema with `type: "object"` and `properties`, every property schema that is a non-empty object, has no `$ref` and no `required` gets `required: false` |
| 05: a property that is a `$ref` stays bare | the rule above skips schemas with `$ref`; also `draft_ref_siblings` deletes every keyword next to a `$ref` in Draft 3 (except references, comments and `$schema`) |
| `divisibleBy: 1` on integers | `divisible_by_implicit` (Draft 2/3, only for `type: "integer"`, so `number` gets nothing) |
| `minLength: 0` on strings | `min_length_implicit` (`type: "string"` without `minLength`) |
| `patternProperties: {}`, `properties: {}`, `additionalProperties`, `minItems: 0`, `uniqueItems: false` | `implicit_object_keywords` (the exact per-draft conditions were not read) |
| 08: `type: "string"` disappears next to `enum` | `enum_with_type` erases `type` when every `enum` value is of the declared type (`type_is_implied_by_enum` in `helpers.h`) |

Consequences tested in experiments 10-16 (section 3) [Observed, reproduced locally]:
- An empty property schema `{}` gets no `required: false`; it becomes a bare reference to the empty node.
- A schema without an explicit `type` is expanded into a union of all types (null, boolean, object, array, string, number), and the object branch then gets the usual defaults. So a missing `type` changes the graph a lot (8 nodes instead of 4 in experiment 11).
- Recursive `$ref` produces a cycle in the graph (experiment 13).
- `required` wrappers only appear under `properties`, not under `patternProperties` (experiment 14).
- Canonicalizing the output of 01 a second time gives byte-identical output.

## 5. What did not work

- Default `gcc 11` and `clang-18`+`libc++` could not build the project (see Setup).
- Black-box tests alone could not explain the node numbering or the merging; we only understood them by reading the source. Our first reading of experiment 04 (as a refutation of the alphabetical order) was wrong.

## 6. Open questions

- Confirm that the inner traversal of `reference_slots` follows sorted key order at every level (only the doc comment and the first lines were read).
- Why does experiment 12 (`type: string`, `enum: ["a", 1]`) produce an "any type" union plus `enum: ["a"]`, while experiment 08 (all enum values strings) produces only the `enum` node? We did not trace which rules interact.
- Which rule expands a missing `type` into the union of all types (experiments 11 and 15)? Not read yet.
- Does the output change across drafts (we only tested Draft 3)?
- Is there an API (not just the CLI) to get the node/edge graph directly instead of reading JSON text?

## 7. Possible next steps

- Trace the rule interaction behind experiment 12 and the rule that expands a missing `type`.
- Read the `apply` function (line 53 of `canonicalize.cc`) and the end of the file (after line 990, where the output is written).
- Test `additionalProperties` as a schema, `disallow` and `dependencies`.
- Test that two object nodes differing only by a property name are not merged (inferred from the skeleton code).
- Test whether merged nodes stay merged when they differ by one constraint.
- Hand the observations to the fingerprint and similarity workstreams.

## Fingerprinting ideas (input for Tasks 3/4)

- Compare the **graph** (nodes plus who references whom), not the raw text or node numbers.
- Treat properties as an unordered set (order is not normalized).
- The merge step is a variant of Weisfeiler-Lehman-style color refinement (Task 3 mentions WL): the initial class comes from the node's own content, and each round refines it using the classes of the referenced nodes, in reference order. The final depth-first numbering could serve as a canonical node order. To be discussed with the fingerprint workstream.
- Useful features: node type, constraint set per node, number of outgoing edges, edge labels (property name vs `additionalProperties` vs `items`), depth.
- Decide whether property **names** should contribute or be ignored (renaming changes text but not structure).
- Treat `required` as a label on the edge from parent to property rather than as a node attribute (it lives in the wrapper around the reference).
- Normalize the `extends` wrapper form (bare `$ref` vs `extends: [$ref]`) before hashing, but keep the `required` value.
- A schema with no explicit `type` is expanded into a union of six branches (experiments 11 and 15), so omitting `type` changes the graph size a lot. Decide whether the expanded and the explicit forms should count as similar.
- Small semantic differences (experiment 16, integer vs number) change only one leaf node, so node-level comparison can score them as very similar.

## Limitations / unclear parts

- Findings are black-box observations of CLI output.
- Source findings come from reading the GitHub head at the time of writing. Two rules (`required_property_implicit`, `enum_with_type`) were checked against the local clone and match. Only the rules relevant to our experiments were read (131 rule files exist). The numbering rule matches the code read so far.
- Experiments 10-16 were first run on a separate build (gcc 13, Debug, Ubuntu 24.04) and then reproduced locally (identical output fingerprints).
- Only Draft 3 and small hand-written schemas were tested.
