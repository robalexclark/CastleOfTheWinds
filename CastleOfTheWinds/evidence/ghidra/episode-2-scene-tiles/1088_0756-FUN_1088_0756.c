// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:0756; signature and types are provisional.
// Calls: [FUN_1088_089e, FUN_1088_1414, FUN_1088_0850]
// Callers: [FUN_1088_03e0]

void __stdcall16far
FUN_1088_0756(int param_1,int param_2,int param_3,int param_4,undefined2 param_5)

{
  byte *pbVar1;
  byte *pbVar2;
  byte *pbVar3;
  int iVar4;
  int iVar5;
  byte *pbVar6;
  int iVar7;
  
  iVar5 = (param_4 - DAT_10d8_4cee) * 0x20;
  pbVar3 = (byte *)((param_4 * 0x40 + param_3) * 3 + 0xcf2);
  do {
    iVar7 = param_3;
    if (param_2 <= iVar7) {
      return;
    }
    for (; (iVar7 < param_2 && ((0xf < *pbVar3 || (pbVar3[2] != 0)))); pbVar3 = pbVar3 + 3) {
      FUN_1088_089e(-(param_1 != 0) & 4,param_5,pbVar3);
      iVar7 = iVar7 + 1;
    }
    if (param_2 <= iVar7) {
      return;
    }
    pbVar2 = pbVar3;
    pbVar6 = pbVar3;
    param_3 = iVar7;
    do {
      pbVar3 = pbVar6 + 3;
      param_3 = param_3 + 1;
      if ((param_2 <= param_3) || ((uint)*pbVar3 != (uint)*pbVar2)) break;
      pbVar1 = pbVar6 + 5;
      pbVar6 = pbVar3;
    } while (*pbVar1 == 0);
    if (param_3 != iVar7) {
      iVar4 = (uint)*pbVar2 * 4;
      FUN_1088_1414(*(byte *)(iVar4 + 0xf5) & 0x7f,param_5);
      FUN_1088_0850(*(undefined2 *)((*(byte *)(iVar4 + 0xf5) & 0x7f) * 2 + 0x3d0e),param_3,iVar7,
                    iVar5 + 0x20,iVar5,param_5);
    }
  } while( true );
}


