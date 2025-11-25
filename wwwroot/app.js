const tableBody = document.querySelector("#fileTable tbody");
const breadcrumb = document.querySelector("#breadcrumb");
const pathInput = document.querySelector("#pathInput");
const homeBtn = document.querySelector("#homeBtn");
const searchForm = document.querySelector("#searchForm");
const searchInput = document.querySelector("#searchInput");
const uploadForm = document.querySelector("#uploadForm");
const uploadInput = document.querySelector("#uploadInput");
const statsPanel = document.querySelector("#statsPanel");
const params = new URLSearchParams(window.location.search);
let currentPath = params.get("path") || "/";
let currentQuery = params.get("query") || "";
async function loadDirectory(path, query = currentQuery) {
  const listUrl = new URL(query ? "/api/files/search" : "/api/files", window.location.origin);
  const statsUrl = new URL("/api/files/stats", window.location.origin);
  if (path && path !== "/") {
    listUrl.searchParams.set("path", path);
    statsUrl.searchParams.set("path", path);
  }
  if (query) listUrl.searchParams.set("query", query);

  const [listResp, statsResp] = await Promise.all([fetch(listUrl), fetch(statsUrl)]);
  if (!listResp.ok) {
    alert("Failed to load folder");
    return;
  }

  const data = await listResp.json();
  const stats = statsResp.ok ? await statsResp.json() : null;
  currentPath = query ? path || "/" : data.currentPath;
  currentQuery = query;

  updateUrl(currentPath, currentQuery);
  renderBreadcrumb({ currentPath, parentPath: data.parentPath ?? null });
  renderRows(data, query);
  renderStats(stats);
}
function updateUrl(path, query) {
  const url = new URL(window.location.href);
  if (path && path !== "/") url.searchParams.set("path", path);
  else url.searchParams.delete("path");
  if (query) url.searchParams.set("query", query);
  else url.searchParams.delete("query");
  window.history.replaceState({}, "", url);
  pathInput.value = path;
  searchInput.value = query;
}

function renderBreadcrumb(data) {
  breadcrumb.innerHTML = "";
  const segments = data.currentPath === "/" ? [""] : data.currentPath.split("/").filter(Boolean);
  let accumulator = "";
  const rootLink = document.createElement("button");
  rootLink.textContent = "Home";
  rootLink.onclick = () => {
    currentQuery = "";
    searchInput.value = "";
    loadDirectory("/");
  };
  breadcrumb.appendChild(rootLink);

  segments.forEach(segment => {
    accumulator += `/${segment}`;
    const btn = document.createElement("button");
    btn.textContent = segment;
    btn.onclick = () => loadDirectory(accumulator || "/");
    breadcrumb.append(" › ", btn);
  });
}

function renderRows(data, query) {
  tableBody.innerHTML = "";

  const rows = query ? data : [...data.folders, ...data.files];

  rows.forEach(item => {
    const tr = document.createElement("tr");

    tr.onclick = () => {
      if (!query && item.isDirectory) {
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
    const actionsCell = document.createElement("td");
    if (!item.isDirectory){
      const downloadBtn = document.createElement("button");
      downloadBtn.type = "button";
      downloadBtn.textContent = "Download";
      downloadBtn.onclick = evt => {
        evt.stopPropagation();
        window.location.href = `/api/files/download?path=${encodeURIComponent(item.relativePath)}`;
      };
      actionsCell.appendChild(downloadBtn);
    }
    tr.append(nameCell, sizeCell, modifiedCell, actionsCell);
    tableBody.appendChild(tr);
  });
}

function renderStats(stats) {
  if (!statsPanel) return;
  if (!stats) {
    statsPanel.textContent = "";
    return;
  }
  const fileLabel = stats.fileCount === 1 ? "file" : "files";
  const folderLabel = stats.folderCount === 1 ? "folder" : "folders";
  statsPanel.textContent = `${stats.fileCount} ${fileLabel} • ${stats.folderCount} ${folderLabel} • ${formatBytes(stats.totalBytes)}`;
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

homeBtn.addEventListener("click", () => {
  currentQuery = "";
  searchInput.value = "";
  loadDirectory("/");
});
searchForm.addEventListener("submit", evt => {
  evt.preventDefault();
  const query = searchInput.value.trim();
  loadDirectory(currentPath, query);
});
uploadForm.addEventListener("submit", async evt => {
  evt.preventDefault();
  const file = uploadInput.files?.[0];
  if (!file) return;
  const formData = new FormData();
  formData.append("file", file);

  const url = new URL("api/files/upload", window.location.origin);
  if (currentPath && currentPath !== "/"){
    url.searchParams.set("path", currentPath);
  }
  const resp = await fetch(url, {method: "POST", body: formData});
  if (!resp.ok){
    alert("Upload failed");
    return;
  }
  uploadInput.value = "";
  loadDirectory(currentPath);
})
window.addEventListener("popstate", () => {
  const qs = new URLSearchParams(window.location.search);
  currentPath = qs.get("path") || "/";
  currentQuery = qs.get("query") || "";
  loadDirectory(currentPath, currentQuery);
});
loadDirectory(currentPath);
