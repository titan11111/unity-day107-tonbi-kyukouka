# Day107 公開ビルドの記録

- 公開先: https://titan11111.github.io/unity-day107-tonbi-kyukouka/
- 公開コミット (gh-pages): a82442a（1つ前: 7405aab）
- Unity: 6000.3.26f1 / WebGL
- ビルド日時: 2026-12-29 10:25 JST ごろ
- ビルド元コミット: なし（Mac の「Days/day107/107 tonbi」の未コミット状態からビルド）

**注意: このブランチの「107 tonbi」は公開版より古いソースです。** 公開版のソースはまだ GitHub にありません。
公開版にはタイトルのカメラ微調整が入っていません（Mac 側のソースには入っています）。

## 成果物の SHA-256
```
68af589cc71e3268d35c2035ee560caf8f8326cce47ed3bfb667537312b6535e  index.html
f5cccdaf520a9ec3317b331c07ff3c8b76bd64b0da57d7fe2fce787723076f4d  Build/Web.data
e9a9df1d24ca5093386adafdc5f782f3434840c8957365b89176aaeb03ce975b  Build/Web.framework.js
758d608348d284fbc3e4e76277f49d699019d213a9604ff597a47a1d167b68ed  Build/Web.loader.js
65bd76ab66876b2dcd9dc947968f06869498415b113a18e35763a720cec45358  Build/Web.wasm
```

## 公開版を1つ前に戻す
gh-pages で `git checkout 7405aab -- . && git commit` して push する（履歴は消さない）。
