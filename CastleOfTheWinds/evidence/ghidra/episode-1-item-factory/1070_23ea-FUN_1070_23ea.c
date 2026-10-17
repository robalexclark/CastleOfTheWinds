// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:23ea; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, FUN_1070_2686, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far FUN_1070_23ea(uint param_1,int param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int iVar3;
  uint uVar4;
  undefined2 uVar5;
  
  uVar5 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1070_2a26(param_1,0x12,0x1ef,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 6;
  puVar2[1] = (undefined1)param_3;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xffbf | 0x80;
  iVar3 = param_3 * 10;
  uVar1 = *(undefined2 *)(iVar3 + 0x24de);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0x24dc);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  if (param_3 == 0) {
    puVar2[9] = puVar2[9] | 1;
  }
  LOCALUNLOCK(0x1070,param_4,uVar5);
  iVar3 = FUN_1068_0b7c(0,*(undefined2 *)(iVar3 + 0x24e0),*(undefined2 *)(iVar3 + 0x24e2),
                        *(undefined2 *)(iVar3 + 0x24da),0xd,3,param_4);
  uVar5 = 0;
  if ((((iVar3 != 0) && (uVar5 = param_4, param_3 != 0)) && ((param_1 & 1) == 0)) &&
     (((param_1 & 0xc) != 0 ||
      ((param_2 != 0 && (uVar4 = FUN_1058_0314(100), uVar4 < (uint)((param_2 + 10) * 2))))))) {
    iVar3 = FUN_1058_0314(param_2);
    FUN_1070_2686(param_1,iVar3 + 1,param_4);
  }
  return uVar5;
}


