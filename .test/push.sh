# 結果を同じブランチの out/ に置く
git config user.name test; git config user.email test@example.com
git add -Af out/$1 && git commit -qm "Test results ($1)"
for i in 1 2 3 4; do git pull -q --rebase --autostash origin "$GITHUB_REF_NAME" && git push -q origin HEAD:"$GITHUB_REF_NAME" && exit 0; sleep 3; done; exit 1
