# 2 つの案を本物の Mac で
macpub/Preview light >/dev/null 2>&1 & sleep 10; kill %1; mkdir -p out/mac2; cd out/mac2
APP=$PWD/../../macpub/Preview
for p in 1 2; do for m in light dark; do "$APP" plan=$p $m & P=$!; sleep 4; screencapture -x $p-$m.png; kill $P; sleep .5; done; done
true
