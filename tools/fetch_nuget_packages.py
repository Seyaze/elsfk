"""递归下载测试所需 NuGet 包到本地文件夹，供离线 restore 使用。

用途：当前沙箱里 .NET 的 TLS 栈访问 nuget.org 会失败，但 Python 可以访问；
因此先用本脚本下载 xunit / Microsoft.NET.Test.Sdk 及其依赖，再让 dotnet restore
只使用本地文件夹作为源，从而验证官方 xunit 测试工程。
"""

from __future__ import annotations

import io
import re
import sys
import urllib.request
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

OUT = Path(r"C:\Users\A1883\Desktop\C#作业\.nuget-local")
ROOTS = [
    ("xunit.v3", "4.0.3"),
    ("xunit", "2.9.3"),
    ("xunit.runner.visualstudio", "2.8.2"),
    ("Microsoft.NET.Test.Sdk", "17.14.2"),
]


def download(url: str) -> bytes:
    with urllib.request.urlopen(url, timeout=120) as response:
        return response.read()


def parse_dependencies(nupkg: bytes) -> list[tuple[str, str]]:
    with zipfile.ZipFile(io.BytesIO(nupkg)) as archive:
        nuspec = next(name for name in archive.namelist() if name.endswith(".nuspec"))
        text = archive.read(nuspec).decode("utf-8-sig")
    root = ET.fromstring(text)
    dependencies: list[tuple[str, str]] = []
    for element in root.iter():
        if element.tag.endswith("dependency"):
            pid = element.attrib.get("id")
            version = element.attrib.get("version")
            if pid and version:
                dependencies.append((pid, version))
    return dependencies


def pick_version(spec: str) -> str:
    spec = spec.strip()
    if spec.startswith("[") or spec.startswith("("):
        inner = spec.strip("[]()")
        first = inner.split(",")[0].strip()
        if first:
            return first
    match = re.search(r"\d+(\.\d+)+([-.][0-9A-Za-z]+)*", spec)
    if match:
        return match.group(0)
    raise ValueError(f"无法解析版本范围: {spec}")


def main() -> int:
    OUT.mkdir(parents=True, exist_ok=True)
    seen: set[tuple[str, str]] = set()
    queue = list(ROOTS)

    while queue:
        pid, version = queue.pop(0)
        version = pick_version(version)
        key = (pid.lower(), version)
        if key in seen:
            continue
        seen.add(key)

        target = OUT / f"{pid}.{version}.nupkg"
        if target.exists() and target.stat().st_size > 0:
            nupkg = target.read_bytes()
        else:
            url = f"https://api.nuget.org/v3-flatcontainer/{pid.lower()}/{version}/{pid.lower()}.{version}.nupkg"
            print(f"download {pid} {version}", flush=True)
            nupkg = download(url)
            target.write_bytes(nupkg)

        for dep_id, dep_version in parse_dependencies(nupkg):
            queue.append((dep_id, dep_version))

    print(f"done: {len(seen)} packages -> {OUT}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
