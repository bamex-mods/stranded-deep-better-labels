using System;
using System.Collections.Generic;
namespace Bamex.StrandedDeep.BetterLabels
{
    [Serializable] public sealed class BSBinding
    {
        public string Kind=""; // 'types' or 'template'
        public string TemplateId="";
        public string[] ItemKeys=new string[0];
        public string Title="";
        public bool IsAuto;
    }
    [Serializable] public sealed class BSRecord
    {
        public string CrateId="";
        public string LastNativeName="";
        public BSBinding Binding=new BSBinding();
    }
    [Serializable] public sealed class BSRecordCollection
    {
        public int Version=1;
        public string WorldKey="";
        public List<BSRecord> Records=new List<BSRecord>();
    }
    [Serializable] public sealed class BSTemplate
    {
        public string Id="";
        public string Category="";
        public string RU="";
        public string EN="";
        public string DE="";
        public string[] InteractiveTypes=new string[0];
        public string[] AttributeTypes=new string[0];
    }
    [Serializable] public sealed class BSCategoryDefinition
    {
        public string Id="";
        public string RU="";
        public string EN="";
        public string DE="";
    }
    [Serializable] public sealed class BSTemplateCollection
    {
        public List<BSTemplate> Templates=new List<BSTemplate>();
        public List<BSCategoryDefinition> Categories=new List<BSCategoryDefinition>();
    }
}
