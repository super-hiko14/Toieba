# 2 つの案を本物の Mac で
macpub/Preview light >/dev/null 2>&1 & sleep 10; kill %1; mkdir -p out/mac3; cd out/mac3
APP=$PWD/../../macpub/Preview
for m in light dark; do "$APP" $m & P=$!; sleep 4; screencapture -x $m.png; kill $P; sleep .5; done
true
