using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace WhiteSparrow.Shared.Logging.Console.Generator
{
	/// <summary>Turns marked members and classes into models, or into the errors that say why they cannot be entries.</summary>
	internal static class MemberReader
	{
		public const string c_OptionsAttribute = "WhiteSparrow.Shared.Logging.Console.ConsoleOptionsAttribute";
		private const string c_RangeAttribute = "WhiteSparrow.Shared.Logging.Console.ConsoleRangeAttribute";
		private const string c_Supported = "The console takes int, float, bool, string, enums, GameObject and classes derived from MonoBehaviour.";

		public static ClassResult ReadClass(GeneratorAttributeSyntaxContext context, CancellationToken cancellation)
		{
			var type = (INamedTypeSymbol)context.TargetSymbol;
			var errors = new List<ErrorModel>();
			LocationModel? location = LocationModel.From(context.TargetNode is Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax node ? node.Identifier.GetLocation() : null);

			if (FindHidden(type) is { } hidden)
				errors.Add(Error(Errors.c_NotReachable, location, hidden.Name, type.Name));
			if (DescribeBadClass(type) is { } reason)
				errors.Add(Error(Errors.c_BadOptionsClass, location, type.Name, reason));

			ClassModel? model = errors.Count == 0 ? new ClassModel(NameOf(type), GroupOf(type)) : null;
			return new ClassResult(model, new EquatableArray<ErrorModel>(errors));
		}

		public static MemberResult ReadCommand(GeneratorAttributeSyntaxContext context, CancellationToken cancellation)
		{
			var method = (IMethodSymbol)context.TargetSymbol;
			var reader = new Reading(method, context);

			if (method.MethodKind != MethodKind.Ordinary)
				return reader.Fail(Errors.c_BadMethod, "is not an ordinary method");
			if (method.IsGenericMethod)
				reader.Error(Errors.c_BadMethod, "is generic");
			reader.CheckOwner(method);

			var parameters = new List<ParameterModel>();
			foreach (IParameterSymbol parameter in method.Parameters)
			{
				if (parameter.RefKind == RefKind.Ref || parameter.RefKind == RefKind.Out || parameter.IsParams)
				{
					string word =
						parameter.IsParams ? "params"
						: parameter.RefKind == RefKind.Out ? "out"
						: "ref";
					reader.Error(Errors.c_BadMethod, $"has a {word} parameter, '{parameter.Name}'");
					continue;
				}

				ParameterModel? model = reader.ReadValue(
					parameter,
					parameter.Name,
					parameter.Type,
					true,
					parameter.HasExplicitDefaultValue,
					parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null
				);
				if (model != null)
					parameters.Add(model);
			}

			if (method.ReturnType.IsRefLikeType || method.ReturnType is IPointerTypeSymbol || method.ReturnType is IFunctionPointerTypeSymbol)
				reader.Error(Errors.c_UnsupportedType, $"a result of type {method.ReturnType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)} cannot be shown as text.");
			if (reader.Hotkey != null && method.Parameters.FirstOrDefault(p => !p.HasExplicitDefaultValue && !p.IsParams) is { } required)
				reader.Error(Errors.c_BadHotkey, $"it needs a value for '{required.Name}'. A default value would do.");

			return reader.Finish(parameters, null, !method.ReturnsVoid, false);
		}

		public static MemberResult ReadOption(GeneratorAttributeSyntaxContext context, CancellationToken cancellation)
		{
			ISymbol member = context.TargetSymbol;
			var reader = new Reading(member, context);
			reader.CheckOwner(member);

			ITypeSymbol type;
			bool canSet;
			if (member is IPropertySymbol property)
			{
				if (property.IsIndexer)
					return reader.Fail(Errors.c_BadMethod, "is an indexer");
				if (property.GetMethod == null || !IsReachable(property.GetMethod))
					reader.Error(Errors.c_NotReachable, $"the getter of {member.Name}", true);
				type = property.Type;
				canSet = property.SetMethod is { IsInitOnly: false } setter && IsReachable(setter);
			}
			else
			{
				var field = (IFieldSymbol)member;
				type = field.Type;
				canSet = !field.IsReadOnly && !field.IsConst;
			}

			ParameterModel? value = reader.ReadValue(member, reader.Label, type, false, false, null);
			if (reader.Hotkey != null && value != null && (value.Kind != "Bool" || !canSet))
				reader.Error(Errors.c_BadHotkey, "only a bool that can be set has something to flip.");
			if (reader.Storage != null && !canSet)
				reader.Error(Errors.c_BadStorage);

			return reader.Finish(Array.Empty<ParameterModel>(), value, false, canSet);
		}

		/// <summary>One marked member while it is read.</summary>
		private sealed class Reading
		{
			private readonly ISymbol m_member;
			private readonly AttributeData m_attribute;
			private readonly LocationModel? m_location;
			private readonly List<ErrorModel> m_errors = new List<ErrorModel>();
			private readonly string? m_path;

			// The compiler or another marked thing has reported it already, so there is no entry and no error of its own.
			private bool m_isBroken;

			public Reading(ISymbol member, GeneratorAttributeSyntaxContext context)
			{
				m_member = member;
				m_attribute = context.Attributes[0];
				m_location = LocationModel.From(
					member.Locations.FirstOrDefault(l => l.SourceTree == context.TargetNode.SyntaxTree && context.TargetNode.Span.Contains(l.SourceSpan)) ?? context.TargetNode.GetLocation()
				);
				m_path = ConsoleNames.NormalizePath(m_attribute.ConstructorArguments.FirstOrDefault().Value as string ?? string.Empty);
				Hotkey = Text("Hotkey");
				Storage = Text("Storage");
				Label = m_path != null ? ConsoleNames.LabelOf(m_path) : ConsoleNames.ToWords(member.Name);
			}

			public string? Hotkey { get; }
			public string? Storage { get; }
			public string Label { get; }

			private string Name => m_member.ContainingType == null ? m_member.Name : m_member.ContainingType.Name + "." + m_member.Name;

			public void Error(string id, params string[] arguments) => m_errors.Add(MemberReader.Error(id, m_location, new[] { Name }.Concat(arguments).ToArray()));

			/// <summary>An error whose first word is not the member itself.</summary>
			public void Error(string id, string subject, bool _) => m_errors.Add(MemberReader.Error(id, m_location, subject, Name));

			public MemberResult Fail(string id, string reason)
			{
				Error(id, reason);
				return new MemberResult(null, Name, m_location, new EquatableArray<ErrorModel>(m_errors));
			}

			/// <summary>Whether generated code can name the member, and whether an instance member has an object to act on.</summary>
			public void CheckOwner(ISymbol member)
			{
				INamedTypeSymbol? type = member.ContainingType;
				if (type == null)
				{
					m_isBroken = true;
					return;
				}

				ISymbol? hidden = IsReachable(member) ? FindHidden(type) : member;
				if (hidden != null)
					Error(Errors.c_NotReachable, hidden.Name, true);

				if (!member.IsStatic)
				{
					if (FindAttribute(type, c_OptionsAttribute) == null)
						Error(Errors.c_NoOptionsObject);
					else if (DescribeBadClass(type) != null)
						m_isBroken = true;
				}
				else if (IsGeneric(type))
				{
					Error(Errors.c_BadMethod, "is in a generic class");
				}
			}

			public ParameterModel? ReadValue(ISymbol owner, string name, ITypeSymbol type, bool isParameter, bool hasDefault, object? defaultValue)
			{
				if (type.TypeKind == TypeKind.Error)
				{
					m_isBroken = true;
					return null;
				}

				string subject = isParameter ? $"the parameter '{name}'" : "it";
				string? kind = KindOf(type);
				if (kind == null || (kind == "Object" && !isParameter))
				{
					string typeName = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
					Error(
						Errors.c_UnsupportedType,
						kind == null ? $"{subject} is of type {typeName}. {c_Supported}" : $"an option cannot be a scene object ({typeName}). Take it as a parameter of a command."
					);
					return null;
				}

				string? min = null;
				string? max = null;
				if (FindAttribute(owner, c_RangeAttribute) is { ConstructorArguments: { Length: 2 } range })
				{
					if (kind != "Int" && kind != "Float")
					{
						Error(Errors.c_UnsupportedType, $"{subject} has a [ConsoleRange], which only an int or a float can have.");
						return null;
					}

					double a = Convert.ToDouble(range[0].Value, CultureInfo.InvariantCulture);
					double b = Convert.ToDouble(range[1].Value, CultureInfo.InvariantCulture);
					min = DoubleLiteral(Math.Min(a, b));
					max = DoubleLiteral(Math.Max(a, b));
				}

				var names = new List<string>();
				var values = new List<long>();
				if (kind == "Enum")
				{
					foreach (IFieldSymbol field in type.GetMembers().OfType<IFieldSymbol>().Where(f => f.HasConstantValue))
					{
						names.Add(field.Name);
						values.Add(ToLong(field.ConstantValue));
					}
				}

				return new ParameterModel(
					name,
					kind,
					kind == "Enum" || kind == "Object" ? NameOf(type) : null,
					new EquatableArray<string>(names),
					new EquatableArray<long>(values),
					min,
					max,
					hasDefault ? DefaultOf(kind, defaultValue) : null
				);
			}

			public MemberResult Finish(IEnumerable<ParameterModel> parameters, ParameterModel? value, bool hasResult, bool canSet)
			{
				if (m_errors.Count > 0 || m_isBroken)
					return new MemberResult(null, Name, m_location, new EquatableArray<ErrorModel>(m_errors));

				INamedTypeSymbol type = m_member.ContainingType;
				string typeName = NameOf(type);
				string memberName = Escape(m_member.Name);
				string group = GroupOf(type);
				string local = m_path ?? Label;
				bool hasFullPath = m_member.IsStatic && m_path != null;
				var entry = new EntryModel(
					hasFullPath ? local : group + "/" + local,
					local,
					m_member.IsStatic ? null : typeName,
					m_member.IsStatic ? typeName + "." + memberName : "((" + typeName + ")target)." + memberName,
					new EquatableArray<ParameterModel>(parameters),
					value,
					hasResult,
					canSet,
					Text("Description"),
					Hotkey,
					Storage,
					Flag("ApplyAfterSceneLoad"),
					Flag("Release")
				);
				return new MemberResult(entry, Name, m_location, EquatableArray<ErrorModel>.Empty);
			}

			private string? Text(string name)
			{
				var text = m_attribute.NamedArguments.FirstOrDefault(a => a.Key == name).Value.Value as string;
				return string.IsNullOrWhiteSpace(text) ? null : text;
			}

			private bool Flag(string name) => m_attribute.NamedArguments.FirstOrDefault(a => a.Key == name).Value.Value is true;
		}

		private static string? KindOf(ITypeSymbol type)
		{
			switch (type.SpecialType)
			{
				case SpecialType.System_Int32:
					return "Int";
				case SpecialType.System_Single:
					return "Float";
				case SpecialType.System_Boolean:
					return "Bool";
				case SpecialType.System_String:
					return "String";
			}

			if (type.TypeKind == TypeKind.Enum)
				return "Enum";
			if (type.TypeKind != TypeKind.Class)
				return null;
			return IsNamed(type, "UnityEngine.GameObject") || DerivesFrom(type, "UnityEngine.MonoBehaviour") ? "Object" : null;
		}

		private static string DefaultOf(string kind, object? value)
		{
			switch (kind)
			{
				case "Int":
					return "From(" + Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) + ")";
				case "Float":
					return "From(" + FloatLiteral(Convert.ToSingle(value, CultureInfo.InvariantCulture)) + ")";
				case "Bool":
					return value is true ? "From(true)" : "From(false)";
				case "String":
					return value is string text ? "From(" + SymbolDisplay.FormatLiteral(text, true) + ")" : "From((string)null)";
				case "Enum":
					return "FromEnum(" + LongLiteral(ToLong(value)) + ")";
				default:
					return "From((global::UnityEngine.Object)null)";
			}
		}

		public static string LongLiteral(long value) => value == long.MinValue ? "long.MinValue" : value.ToString(CultureInfo.InvariantCulture) + "L";

		private static string FloatLiteral(float value)
		{
			if (float.IsNaN(value))
				return "float.NaN";
			if (float.IsInfinity(value))
				return value > 0 ? "float.PositiveInfinity" : "float.NegativeInfinity";
			return value.ToString("G9", CultureInfo.InvariantCulture) + "f";
		}

		private static string DoubleLiteral(double value)
		{
			if (double.IsNaN(value))
				return "double.NaN";
			if (double.IsInfinity(value))
				return value > 0 ? "double.PositiveInfinity" : "double.NegativeInfinity";
			return value.ToString("R", CultureInfo.InvariantCulture) + "d";
		}

		private static long ToLong(object? value) => value is ulong big ? unchecked((long)big) : Convert.ToInt64(value ?? 0, CultureInfo.InvariantCulture);

		/// <summary>Why a class cannot have <c>[ConsoleOptions]</c>, or null when it can.</summary>
		private static string? DescribeBadClass(INamedTypeSymbol type)
		{
			if (DerivesFrom(type, "UnityEngine.Object"))
				return "a Unity object. Use a plain class, or take the object as a command's parameter.";
			if (type.IsStatic)
				return "static. Its static members need no [ConsoleOptions].";
			if (type.IsAbstract)
				return "abstract";
			return IsGeneric(type) ? "generic, or in a generic class" : null;
		}

		private static string GroupOf(INamedTypeSymbol type)
		{
			var group = FindAttribute(type, c_OptionsAttribute)?.ConstructorArguments.FirstOrDefault().Value as string;
			return ConsoleNames.NormalizePath(group ?? string.Empty) ?? ConsoleNames.ToGroup(type.Name);
		}

		private static bool IsReachable(ISymbol symbol) => symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

		/// <summary>The class, or one around it, that generated code cannot name.</summary>
		private static INamedTypeSymbol? FindHidden(INamedTypeSymbol? type)
		{
			for (; type != null; type = type.ContainingType)
			{
				if (!IsReachable(type))
					return type;
			}

			return null;
		}

		private static bool IsGeneric(INamedTypeSymbol? type)
		{
			for (; type != null; type = type.ContainingType)
			{
				if (type.IsGenericType)
					return true;
			}

			return false;
		}

		private static bool DerivesFrom(ITypeSymbol type, string baseType)
		{
			for (INamedTypeSymbol? b = type.BaseType; b != null; b = b.BaseType)
			{
				if (IsNamed(b, baseType))
					return true;
			}

			return false;
		}

		private static AttributeData? FindAttribute(ISymbol symbol, string name) => symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass != null && IsNamed(a.AttributeClass, name));

		private static bool IsNamed(ITypeSymbol type, string name) => type.ToDisplayString() == name;

		private static string NameOf(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

		private static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

		private static ErrorModel Error(string id, LocationModel? location, params string[] arguments) => new ErrorModel(id, location, new EquatableArray<string>(arguments));
	}
}
