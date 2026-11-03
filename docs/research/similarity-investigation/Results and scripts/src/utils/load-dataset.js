const fs = require("fs");
const path = require("path");

const projectRoot = path.join(__dirname, "../..");

const datasetPath = path.join(projectRoot, "dataset");
const schemasPath = path.join(datasetPath, "schemas");

function loadCases() {
  const casesPath = path.join(datasetPath, "cases.json");

  const data = JSON.parse(
    fs.readFileSync(casesPath, "utf8")
  );

  return data;
}

function loadSchema(filename) {
  const schemaPath = path.join(schemasPath, filename);

  if (!fs.existsSync(schemaPath)) {
    throw new Error(`Schema not found: ${filename}`);
  }

  return JSON.parse(
    fs.readFileSync(schemaPath, "utf8")
  );
}

module.exports = {
  loadCases,
  loadSchema
};
