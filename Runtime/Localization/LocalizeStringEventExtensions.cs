using System;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.SmartFormat.PersistentVariables;

namespace GameBase.Localization
{
    /// <summary>
    /// <see cref="LocalizeStringEvent"/> の拡張メソッド。
    /// </summary>
    public static class LocalizeStringEventExtensions
    {
        /// <summary>
        /// 変数を登録する（同名があれば置き換える）。
        /// 表示には反映されないので、最後に <see cref="LocalizeStringEvent.RefreshString"/> を呼ぶこと。
        /// </summary>
        /// <param name="target">登録先。</param>
        /// <param name="name">Smart Stringで参照する変数名。<c>null</c> は指定できない。</param>
        /// <param name="value">登録する変数。<c>null</c> は指定できない。</param>
        /// <returns>続けて呼び出せるように <paramref name="target"/> を返す。</returns>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> または <paramref name="value"/> が <c>null</c> の場合。</exception>
        public static LocalizeStringEvent SetVariable(
            this LocalizeStringEvent target, string name, IVariable value)
        {
            if (name == null)
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            // Add は同名の変数があれば置き換える
            target.StringReference.Add(name, value);
            return target;
        }
    }
}
