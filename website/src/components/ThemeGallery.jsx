import React from 'react';
import useBaseUrl from '@docusaurus/useBaseUrl';

const themes = [
  ['DarkMono', '黒系背景と白文字。Prefabのデフォルト配色'],
  ['BlackCyan', 'VizVidの待機画面に合わせたグレー、白文字、シアンの差し色'],
  ['Mint', 'iwaSyncのチャコールグレーとシアンの文字'],
  ['Amber', '濃紺とオレンジ'],
  ['Orchid', 'YamaPlayerの黒い背景、白い文字、ピンクのアクセント'],
  ['Periwinkle', 'KineL V3のダークグレーと白い文字'],
  ['RedBlack', '黒と赤、白い文字'],
  ['WhiteBlue', '白と青、濃紺の文字'],
  ['Monochrome', '白と黒の無彩色'],
  ['DefaultThemeGlass', '旧DefaultThemeの半透明配色'],
];

export default function ThemeGallery() {
  const base = useBaseUrl('/img/themes/');
  return <div className="avec-theme-gallery">
    {themes.map(([name, description]) => <figure key={name}>
      <a href={`${base}${name}.svg`} aria-label={`${name}の配色見本を大きく表示`}>
        <img src={`${base}${name}.svg`} alt={`${name}：${description}`} width="540" height="326" loading="lazy" />
      </a>
      <figcaption><strong>{name}</strong><span>{description}</span></figcaption>
    </figure>)}
  </div>;
}
