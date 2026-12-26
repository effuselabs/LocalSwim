#!/bin/bash
# Runs the LocalSwim Phase 0 trial on this Mac and records what the Mac is. The Mac version of phase0.ps1.
# phase0.sh [--model 2B|4B] [--runs 3] [--tasks 1,2,5] [--seed n] [--results folder] [--gpu-layers 99]
# Downloads llama.cpp and one Qwen3-VL model into .tools once, with checksums checked. Nothing it starts after that needs the internet.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
model=4B runs=3 tasks=1,2,5 seed=$((RANDOM + 1)) layers=99 results=
while [ $# -gt 1 ]; do
  case "$1" in
    --model) model=$2 ;; --runs) runs=$2 ;; --tasks) tasks=$2 ;; --seed) seed=$2 ;;
    --results) results=$2 ;; --gpu-layers) layers=$2 ;; *) echo "Unknown option $1"; exit 2 ;;
  esac
  shift 2
done
case "$model" in 2B|4B) ;; *) echo "The model is 2B or 4B."; exit 2 ;; esac
results=${results:-$here/results/$(date +%Y-%m-%d-%H%M)-$model}
tools=$here/.tools
mkdir -p "$tools" "$results"
[ -d "$here/LocalSwim.app" ] && [ -x "$here/checker/localswim-checker" ] || { echo "Programs not found. See prototype/README.md."; exit 1; }

get() { # get <url> <file> <sha256>
  [ -f "$2" ] && return
  echo "Downloading $(basename "$2")..."
  curl -fsSL --retry 3 "$1" -o "$2.part"
  echo "$3  $2.part" | shasum -a 256 -c - >/dev/null || { rm "$2.part"; echo "Checksum did not match for $1"; exit 1; }
  mv "$2.part" "$2"
}

server=$(find "$tools/llama" -name llama-server -type f 2>/dev/null | head -1 || true)
if [ -z "$server" ]; then
  # Not every release carries Mac builds, so take the newest one that does.
  curl -fsSL ${GH_TOKEN:+-H "Authorization: Bearer $GH_TOKEN"} 'https://api.github.com/repos/ggml-org/llama.cpp/releases?per_page=30' > "$tools/releases.json"
  read -r tag url digest < <(jq -r '[.[] | .tag_name as $t | .assets[] | select((.name | test("bin-macos-arm64\\.(tar\\.gz|zip)$")) and .digest)
    | "\($t) \(.browser_download_url) \(.digest | ltrimstr("sha256:"))"][0] // empty' "$tools/releases.json") || true
  [ -n "${digest:-}" ] || { echo "No llama.cpp Mac build with a checksum in the last 30 releases."; exit 1; }
  get "$url" "$tools/$(basename "$url")" "$digest"
  mkdir -p "$tools/llama"
  tar -xf "$tools/$(basename "$url")" -C "$tools/llama"
  echo "$tag" > "$tools/llama/version.txt"
  server=$(find "$tools/llama" -name llama-server -type f | head -1)
fi

gguf=$tools/Qwen3VL-$model-Q4_K_M.gguf
if [ ! -f "$gguf" ]; then
  repo=Qwen/Qwen3-VL-$model-Instruct-GGUF
  read -r file sha < <(curl -fsSL "https://huggingface.co/api/models/$repo/tree/main" |
    jq -r '[.[] | select((.path | test("Q4_K_M\\.gguf$")) and (.path | test("mmproj") | not)) | "\(.path) \(.lfs.oid)"][0] // empty') || true
  [ -n "${sha:-}" ] || { echo "No Q4_K_M file in $repo."; exit 1; }
  get "https://huggingface.co/$repo/resolve/main/$file" "$gguf" "$sha"
fi

# What this Mac is. No names, serial numbers or user details.
jq -n --arg macos "$(sw_vers -productVersion)" --arg chip "$(sysctl -n machdep.cpu.brand_string)" --argjson memoryGB $(($(sysctl -n hw.memsize) / 1073741824)) \
  --arg llamaCpp "$(cat "$tools/llama/version.txt")" --arg gpuLayers "$layers" --arg model "$(basename "$gguf")" \
  --arg modelSha256 "$(shasum -a 256 "$gguf" | cut -d' ' -f1)" '$ARGS.named' | tee "$results/pc.json"

code=0
"$here/checker/localswim-checker" --agent "$here/LocalSwim.app" --server "$server" --model "$gguf" --gpu-layers "$layers" \
  --out "$results" --runs "$runs" --tasks "$tasks" --seed "$seed" || code=$?
echo "Results: $results"
exit $code
