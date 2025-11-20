const tableBody = document.querySelector("#fileTable tbody");
const breadcrumb = document.querySelector("#breadcrumb");
const pathInput = document.querySelector("#pathInput");
const homeBtn = document.querySelector("#homeBtn");

const params = new URLSearchParams(window.location.search);
let currentPath = params.get("path") || "/";

async function loadDirectory(path) {
  const url = new URL("/api/files", window.location.origin);
  if (path && path !== "/") {
    url.searchParams.set("path", path);
  }

  const resp = await fetch(url);
  if (!resp.ok) {
    alert("Failed to load folder");
    return;
  }

  const data = await resp.json();
  currentPath = data.currentPath;
  updateUrl(currentPath);
  renderBreadcrumb(data);
  renderRows(data);
}

function updateUrl(path) {
  const url = new URL(window.location.href);
  if (path && path !== "/") {
    url.searchParams.set("path", path);
  } else {
    url.searchParams.delete("path");
  }
  window.history.replaceState({}, "", url);
  pathInput.value = path;
}

function renderBreadcrumb(data) {
  breadcrumb.innerHTML = "";
  const segments = data.currentPath === "/" ? [""] : data.currentPath.split("/").filter(Boolean);
  let accumulator = "";
  const rootLink = document.createElement("button");
  rootLink.textContent = "Home";
  rootLink.onclick = () => loadDirectory("/");
  breadcrumb.appendChild(rootLink);

  segments.forEach(segment => {
    accumulator += `/${segment}`;
    const btn = document.createElement("button");
    btn.textContent = segment;
    btn.onclick = () => loadDirectory(accumulator || "/");
    breadcrumb.append(" › ", btn);
  });
}

function renderRows(data) {
  tableBody.innerHTML = "";

  const addRow = item => {
    const tr = document.createElement("tr");
    tr.onclick = () => {
      if (item.isDirectory) {
        loadDirectory(item.relativePath);
      }
    };

    const nameCell = document.createElement("td");
    nameCell.textContent = item.isDirectory ? `📁 ${item.name}` : item.name;

    const sizeCell = document.createElement("td");
    sizeCell.textContent = item.isDirectory ? "—" : formatBytes(item.sizeBytes);

    const modifiedCell = document.createElement("td");
    modifiedCell.textContent = new Intl.RelativeTimeFormat("en", { numeric: "auto" })
      .format(...relativeTimeParts(new Date(item.lastModifiedUtc)));

    tr.append(nameCell, sizeCell, modifiedCell);
    tableBody.appendChild(tr);
  };

  [...data.folders, ...data.files].forEach(addRow);
}

function formatBytes(bytes) {
  if (bytes === 0) return "0 B";
  const units = ["B", "KB", "MB", "GB"];
  const i = Math.floor(Math.log(bytes) / Math.log(1024));
  return `${(bytes / Math.pow(1024, i)).toFixed(1)} ${units[i]}`;
}

function relativeTimeParts(date) {
  const now = new Date();
  const diff = date - now;
  const minutes = Math.round(diff / 60000);
  if (Math.abs(minutes) < 60) return [minutes, "minute"];
  const hours = Math.round(minutes / 60);
  if (Math.abs(hours) < 24) return [hours, "hour"];
  const days = Math.round(hours / 24);
  return [days, "day"];
}

homeBtn.addEventListener("click", () => loadDirectory("/"));
loadDirectory(currentPath);
