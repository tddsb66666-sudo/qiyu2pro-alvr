#!/usr/bin/env python3
"""把当前目录打包成可直接分发的 zip。

用法：
    python make_release.py            # 生成 qiyu2pro-release-v1.0.zip
    python make_release.py 1.1        # 指定版本号

注意：zip 内文件名使用 UTF-8 并设置通用标志位 bit 11，
Windows 10 1903 以上可直接正确解压中文文件名。
"""

import os
import sys
import zipfile

VERSION = sys.argv[1] if len(sys.argv) > 1 else "1.0"
OUT = f"qiyu2pro-release-v{VERSION}.zip"

# 不打包的内容
EXCLUDE_DIRS = {".git", "__pycache__", ".idea", ".vscode"}
EXCLUDE_FILES = {OUT, "make_release.py", ".gitignore"}


def main():
    root = os.path.dirname(os.path.abspath(__file__))
    count = 0
    total = 0

    with zipfile.ZipFile(OUT, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for dirpath, dirnames, filenames in os.walk(root):
            dirnames[:] = [d for d in dirnames if d not in EXCLUDE_DIRS]
            for name in filenames:
                if name in EXCLUDE_FILES:
                    continue
                full = os.path.join(dirpath, name)
                rel = os.path.relpath(full, root)
                # 统一用 / 分隔，避免解压后层级错乱
                arc = rel.replace(os.sep, "/")
                zf.write(full, arc)
                count += 1
                total += os.path.getsize(full)

    size = os.path.getsize(OUT)
    print(f"打包完成: {OUT}")
    print(f"  文件数   : {count}")
    print(f"  原始体积 : {total / 1024 / 1024:.1f} MB")
    print(f"  压缩后   : {size / 1024 / 1024:.1f} MB")


if __name__ == "__main__":
    main()
